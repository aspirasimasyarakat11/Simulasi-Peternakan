using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Atomically transfers one living animal between farms and settles both sides
    /// of the sale in their append-only finance ledgers.
    /// </summary>
    public sealed class SqliteAnimalTradeStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAnimalTradeStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<PersistedAnimalTrade> PurchaseAsync(AnimalId animalId,
            string sellerFarmId, string buyerFarmId, decimal price, string currencyCode,
            SimulationTime at, string referenceCode, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sellerFarmId))
                throw new ArgumentException("Seller farm ID is required.", nameof(sellerFarmId));
            if (string.IsNullOrWhiteSpace(buyerFarmId))
                throw new ArgumentException("Buyer farm ID is required.", nameof(buyerFarmId));
            string seller = sellerFarmId.Trim();
            string buyer = buyerFarmId.Trim();
            if (string.Equals(seller, buyer, StringComparison.Ordinal))
                throw new InvalidOperationException("Seller and buyer must be different farms.");
            if (price <= 0)
                throw new ArgumentOutOfRangeException(nameof(price), "Animal sale price must be positive.");
            if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
                throw new ArgumentException("A three-letter currency code is required.", nameof(currencyCode));
            if (string.IsNullOrWhiteSpace(referenceCode))
                throw new ArgumentException("Trade reference code is required.", nameof(referenceCode));

            string currency = currencyCode.Trim().ToUpperInvariant();
            string reference = referenceCode.Trim();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            string currentOwner;
            int lifecycleStatus;
            string speciesCode;
            await using (var animalLookup = connection.CreateCommand())
            {
                animalLookup.Transaction = (SqliteTransaction)transaction;
                animalLookup.CommandText = @"SELECT a.species_code, a.lifecycle_status, o.farm_id
                    FROM animals a INNER JOIN animal_current_ownership o ON o.animal_id = a.animal_id
                    WHERE a.animal_id = $animal";
                animalLookup.Parameters.AddWithValue("$animal", animalId.ToString());
                await using var reader = await animalLookup.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    throw new InvalidOperationException("Animal identity or current ownership was not found.");
                speciesCode = reader.GetString(0);
                lifecycleStatus = reader.GetInt32(1);
                currentOwner = reader.GetString(2);
            }

            if (!string.Equals(currentOwner, seller, StringComparison.Ordinal))
                throw new InvalidOperationException("Seller is not the current owner of this animal.");
            if (lifecycleStatus != (int)AnimalLifecycleStatus.Alive)
                throw new InvalidOperationException("Only living animals can be traded.");

            FinanceState buyerFinance = await ReadFinanceStateAsync(connection, (SqliteTransaction)transaction,
                buyer, currency, cancellationToken).ConfigureAwait(false);
            FinanceState sellerFinance = await ReadFinanceStateAsync(connection, (SqliteTransaction)transaction,
                seller, currency, cancellationToken).ConfigureAwait(false);
            if (at.TotalHours < buyerFinance.LatestHour || at.TotalHours < sellerFinance.LatestHour)
                throw new InvalidOperationException("Animal trade must not precede either farm's latest finance transaction.");
            if (at.TotalHours < buyerFinance.LatestHour || at.TotalHours < sellerFinance.LatestHour)
                throw new InvalidOperationException("Animal trade must be chronological.");
            if (price > buyerFinance.Balance)
                throw new InvalidOperationException("Buyer has insufficient farm funds.");

            var transferId = Guid.NewGuid();
            await using (var transferInsert = connection.CreateCommand())
            {
                transferInsert.Transaction = (SqliteTransaction)transaction;
                transferInsert.CommandText = @"INSERT INTO animal_ownership_transfers
                    (transfer_id, animal_id, previous_owner_farm_id, new_owner_farm_id,
                     simulation_hour, reference_code, recorded_at_utc)
                    VALUES ($id, $animal, $seller, $buyer, $hour, $reference, $recorded)";
                transferInsert.Parameters.AddWithValue("$id", transferId.ToString("D"));
                transferInsert.Parameters.AddWithValue("$animal", animalId.ToString());
                transferInsert.Parameters.AddWithValue("$seller", seller);
                transferInsert.Parameters.AddWithValue("$buyer", buyer);
                transferInsert.Parameters.AddWithValue("$hour", at.TotalHours);
                transferInsert.Parameters.AddWithValue("$reference", reference);
                transferInsert.Parameters.AddWithValue("$recorded", DateTimeOffset.UtcNow.ToString("O"));
                await transferInsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await using (var ownerUpdate = connection.CreateCommand())
            {
                ownerUpdate.Transaction = (SqliteTransaction)transaction;
                ownerUpdate.CommandText = @"UPDATE animal_current_ownership SET farm_id = $buyer
                    WHERE animal_id = $animal AND farm_id = $seller";
                ownerUpdate.Parameters.AddWithValue("$buyer", buyer);
                ownerUpdate.Parameters.AddWithValue("$animal", animalId.ToString());
                ownerUpdate.Parameters.AddWithValue("$seller", seller);
                if (await ownerUpdate.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
                    throw new InvalidOperationException("Animal ownership changed while the trade was being settled.");
            }

            decimal buyerBalance = checked(buyerFinance.Balance - price);
            decimal sellerBalance = checked(sellerFinance.Balance + price);
            await InsertFinanceEntryAsync(connection, (SqliteTransaction)transaction, buyer, buyerFinance,
                at, FinanceTransactionType.AnimalPurchase, price, currency,
                "Purchased " + speciesCode + " animal " + animalId, reference, buyerBalance,
                cancellationToken).ConfigureAwait(false);
            await InsertFinanceEntryAsync(connection, (SqliteTransaction)transaction, seller, sellerFinance,
                at, FinanceTransactionType.AnimalSale, price, currency,
                "Sold " + speciesCode + " animal " + animalId, reference, sellerBalance,
                cancellationToken).ConfigureAwait(false);

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return new PersistedAnimalTrade(transferId, animalId, seller, buyer, speciesCode,
                at, price, currency, reference, buyerBalance, sellerBalance);
        }

        private static async Task<FinanceState> ReadFinanceStateAsync(SqliteConnection connection,
            SqliteTransaction transaction, string farmId, string currencyCode,
            CancellationToken cancellationToken)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"SELECT entry_sequence, simulation_hour, balance_after_decimal, currency_code
                FROM farm_finance_transactions WHERE farm_id = $farm
                ORDER BY entry_sequence DESC LIMIT 1";
            command.Parameters.AddWithValue("$farm", farmId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException("Both farms must have an opening finance balance before trading.");
            long sequence = reader.GetInt64(0);
            long hour = reader.GetInt64(1);
            decimal balance = decimal.Parse(reader.GetString(2), CultureInfo.InvariantCulture);
            string persistedCurrency = reader.GetString(3);
            if (!string.Equals(persistedCurrency, currencyCode, StringComparison.Ordinal))
                throw new InvalidOperationException("Buyer, seller and trade currency must match.");
            return new FinanceState(sequence, hour, balance);
        }

        private static async Task InsertFinanceEntryAsync(SqliteConnection connection,
            SqliteTransaction transaction, string farmId, FinanceState state, SimulationTime at,
            FinanceTransactionType type, decimal amount, string currencyCode, string description,
            string referenceCode, decimal balanceAfter, CancellationToken cancellationToken)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"INSERT INTO farm_finance_transactions
                (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
                 amount_decimal, currency_code, description, reference_code, balance_after_decimal)
                VALUES ($farm, $sequence, $id, $hour, $type, $amount, $currency,
                        $description, $reference, $balance)";
            command.Parameters.AddWithValue("$farm", farmId);
            command.Parameters.AddWithValue("$sequence", state.LatestSequence + 1);
            command.Parameters.AddWithValue("$id", Guid.NewGuid().ToString("D"));
            command.Parameters.AddWithValue("$hour", at.TotalHours);
            command.Parameters.AddWithValue("$type", (int)type);
            command.Parameters.AddWithValue("$amount", amount.ToString(CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$currency", currencyCode);
            command.Parameters.AddWithValue("$description", description);
            command.Parameters.AddWithValue("$reference", referenceCode);
            command.Parameters.AddWithValue("$balance", balanceAfter.ToString(CultureInfo.InvariantCulture));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        private sealed class FinanceState
        {
            public long LatestSequence { get; }
            public long LatestHour { get; }
            public decimal Balance { get; }
            public FinanceState(long sequence, long hour, decimal balance)
            {
                LatestSequence = sequence;
                LatestHour = hour;
                Balance = balance;
            }
        }
    }

    public sealed class PersistedAnimalTrade
    {
        public Guid TransferId { get; }
        public AnimalId AnimalId { get; }
        public string SellerFarmId { get; }
        public string BuyerFarmId { get; }
        public string SpeciesCode { get; }
        public SimulationTime SimulationTime { get; }
        public decimal Price { get; }
        public string CurrencyCode { get; }
        public string ReferenceCode { get; }
        public decimal BuyerBalanceAfter { get; }
        public decimal SellerBalanceAfter { get; }

        public PersistedAnimalTrade(Guid transferId, AnimalId animalId, string sellerFarmId,
            string buyerFarmId, string speciesCode, SimulationTime simulationTime, decimal price,
            string currencyCode, string referenceCode, decimal buyerBalanceAfter, decimal sellerBalanceAfter)
        {
            TransferId = transferId;
            AnimalId = animalId;
            SellerFarmId = sellerFarmId;
            BuyerFarmId = buyerFarmId;
            SpeciesCode = speciesCode;
            SimulationTime = simulationTime;
            Price = price;
            CurrencyCode = currencyCode;
            ReferenceCode = referenceCode;
            BuyerBalanceAfter = buyerBalanceAfter;
            SellerBalanceAfter = sellerBalanceAfter;
        }
    }
}