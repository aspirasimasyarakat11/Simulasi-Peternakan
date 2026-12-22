using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Atomically settles buyer debit, seller credit, and animal ownership transfer.
    /// Either all three durable changes commit, or none do.
    /// </summary>
    public sealed class SqliteAnimalTradeSettlementStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAnimalTradeSettlementStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<PersistedAnimalSaleSettlement> SettleSaleAsync(AnimalId animalId,
            string sellerFarmId, string buyerFarmId, SimulationTime settledAt,
            decimal salePrice, string currencyCode, string referenceCode,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sellerFarmId))
                throw new ArgumentException("Seller farm ID is required.", nameof(sellerFarmId));
            if (string.IsNullOrWhiteSpace(buyerFarmId))
                throw new ArgumentException("Buyer farm ID is required.", nameof(buyerFarmId));
            if (string.Equals(sellerFarmId.Trim(), buyerFarmId.Trim(), StringComparison.Ordinal))
                throw new InvalidOperationException("Seller and buyer must be different farms.");
            if (salePrice <= 0) throw new ArgumentOutOfRangeException(nameof(salePrice));
            if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
                throw new ArgumentException("A three-letter currency code is required.", nameof(currencyCode));
            if (string.IsNullOrWhiteSpace(referenceCode))
                throw new ArgumentException("Sale reference code is required.", nameof(referenceCode));

            string seller = sellerFarmId.Trim();
            string buyer = buyerFarmId.Trim();
            string currency = currencyCode.Trim().ToUpperInvariant();
            string reference = referenceCode.Trim();

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            string currentOwner;
            int lifecycleStatus;
            await using (var animal = connection.CreateCommand())
            {
                animal.Transaction = (SqliteTransaction)transaction;
                animal.CommandText = @"SELECT o.farm_id, a.lifecycle_status
                    FROM animal_current_ownership o
                    INNER JOIN animals a ON a.animal_id = o.animal_id
                    WHERE o.animal_id = $animal";
                animal.Parameters.AddWithValue("$animal", animalId.ToString());
                await using var reader = await animal.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    throw new InvalidOperationException("Animal ownership has not been registered.");
                currentOwner = reader.GetString(0);
                lifecycleStatus = reader.GetInt32(1);
            }
            if (!string.Equals(currentOwner, seller, StringComparison.Ordinal))
                throw new InvalidOperationException("Seller is not the current owner of this animal.");
            if (lifecycleStatus != (int)AnimalLifecycleStatus.Alive)
                throw new InvalidOperationException("Only a living animal can be sold.");

            var buyerLedger = await ReadLedgerStateAsync(connection, (SqliteTransaction)transaction,
                buyer, cancellationToken).ConfigureAwait(false);
            var sellerLedger = await ReadLedgerStateAsync(connection, (SqliteTransaction)transaction,
                seller, cancellationToken).ConfigureAwait(false);
            if (!string.Equals(buyerLedger.Currency, currency, StringComparison.Ordinal) ||
                !string.Equals(sellerLedger.Currency, currency, StringComparison.Ordinal))
                throw new InvalidOperationException("Sale currency must match both farm ledgers.");
            if (settledAt.TotalHours < buyerLedger.LatestHour || settledAt.TotalHours < sellerLedger.LatestHour)
                throw new InvalidOperationException("Sale settlement cannot predate either farm's latest finance transaction.");
            if (salePrice > buyerLedger.Balance)
                throw new InvalidOperationException("Buyer has insufficient farm funds.");

            decimal buyerBalanceAfter = checked(buyerLedger.Balance - salePrice);
            decimal sellerBalanceAfter = checked(sellerLedger.Balance + salePrice);
            Guid buyerTransactionId = Guid.NewGuid();
            Guid sellerTransactionId = Guid.NewGuid();
            Guid transferId = Guid.NewGuid();

            await InsertFinanceEntryAsync(connection, (SqliteTransaction)transaction,
                buyer, buyerLedger.Sequence + 1, buyerTransactionId, settledAt,
                FinanceTransactionType.AnimalPurchase, salePrice, currency,
                "Animal purchase: " + animalId, reference, buyerBalanceAfter,
                cancellationToken).ConfigureAwait(false);
            await InsertFinanceEntryAsync(connection, (SqliteTransaction)transaction,
                seller, sellerLedger.Sequence + 1, sellerTransactionId, settledAt,
                FinanceTransactionType.AnimalSale, salePrice, currency,
                "Animal sale: " + animalId, reference, sellerBalanceAfter,
                cancellationToken).ConfigureAwait(false);

            await using (var transfer = connection.CreateCommand())
            {
                transfer.Transaction = (SqliteTransaction)transaction;
                transfer.CommandText = @"INSERT INTO animal_ownership_transfers
                    (transfer_id, animal_id, previous_owner_farm_id, new_owner_farm_id,
                     simulation_hour, reference_code, recorded_at_utc)
                    VALUES ($id, $animal, $seller, $buyer, $hour, $reference, $created)";
                transfer.Parameters.AddWithValue("$id", transferId.ToString("D"));
                transfer.Parameters.AddWithValue("$animal", animalId.ToString());
                transfer.Parameters.AddWithValue("$seller", seller);
                transfer.Parameters.AddWithValue("$buyer", buyer);
                transfer.Parameters.AddWithValue("$hour", settledAt.TotalHours);
                transfer.Parameters.AddWithValue("$reference", reference);
                transfer.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
                await transfer.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await using (var ownership = connection.CreateCommand())
            {
                ownership.Transaction = (SqliteTransaction)transaction;
                ownership.CommandText = @"UPDATE animal_current_ownership SET farm_id = $buyer
                    WHERE animal_id = $animal AND farm_id = $seller";
                ownership.Parameters.AddWithValue("$buyer", buyer);
                ownership.Parameters.AddWithValue("$animal", animalId.ToString());
                ownership.Parameters.AddWithValue("$seller", seller);
                if (await ownership.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
                    throw new InvalidOperationException("Animal ownership changed during sale settlement.");
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return new PersistedAnimalSaleSettlement(transferId, buyerTransactionId,
                sellerTransactionId, animalId, seller, buyer, settledAt, salePrice,
                currency, buyerBalanceAfter, sellerBalanceAfter, reference);
        }

        private static async Task<LedgerState> ReadLedgerStateAsync(SqliteConnection connection,
            SqliteTransaction transaction, string farmId, CancellationToken cancellationToken)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"SELECT entry_sequence, simulation_hour,
                balance_after_decimal, currency_code FROM farm_finance_transactions
                WHERE farm_id = $farm ORDER BY entry_sequence DESC LIMIT 1";
            command.Parameters.AddWithValue("$farm", farmId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException("Both farms must have an initialized finance ledger.");
            return new LedgerState(reader.GetInt64(0), reader.GetInt64(1),
                decimal.Parse(reader.GetString(2), CultureInfo.InvariantCulture), reader.GetString(3));
        }

        private static async Task InsertFinanceEntryAsync(SqliteConnection connection,
            SqliteTransaction transaction, string farmId, long sequence, Guid transactionId,
            SimulationTime at, FinanceTransactionType type, decimal amount, string currency,
            string description, string reference, decimal balanceAfter,
            CancellationToken cancellationToken)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"INSERT INTO farm_finance_transactions
                (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
                 amount_decimal, currency_code, description, reference_code, balance_after_decimal)
                VALUES ($farm, $sequence, $id, $hour, $type, $amount, $currency,
                        $description, $reference, $balance)";
            command.Parameters.AddWithValue("$farm", farmId);
            command.Parameters.AddWithValue("$sequence", sequence);
            command.Parameters.AddWithValue("$id", transactionId.ToString("D"));
            command.Parameters.AddWithValue("$hour", at.TotalHours);
            command.Parameters.AddWithValue("$type", (int)type);
            command.Parameters.AddWithValue("$amount", amount.ToString(CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$currency", currency);
            command.Parameters.AddWithValue("$description", description);
            command.Parameters.AddWithValue("$reference", reference);
            command.Parameters.AddWithValue("$balance", balanceAfter.ToString(CultureInfo.InvariantCulture));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        private sealed class LedgerState
        {
            public long Sequence { get; }
            public long LatestHour { get; }
            public decimal Balance { get; }
            public string Currency { get; }

            public LedgerState(long sequence, long latestHour, decimal balance, string currency)
            {
                Sequence = sequence;
                LatestHour = latestHour;
                Balance = balance;
                Currency = currency;
            }
        }
    }
}
