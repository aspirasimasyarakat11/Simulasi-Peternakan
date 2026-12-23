using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Append-only, farm-scoped cash ledger persistence. It validates the expected
    /// balance transition and chronological order inside the same database transaction.
    /// </summary>
    public sealed class SqliteFarmFinanceStore
    {
        private readonly SqliteDatabase _database;

        public SqliteFarmFinanceStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task AppendAsync(string farmId, FinanceTransaction transaction,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (transaction == null) throw new ArgumentNullException(nameof(transaction));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var dbTransaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            long latestSequence;
            long latestHour = 0;
            decimal currentBalance = 0;
            string currencyCode = transaction.CurrencyCode;
            await using (var lookup = connection.CreateCommand())
            {
                lookup.Transaction = (SqliteTransaction)dbTransaction;
                lookup.CommandText = @"SELECT entry_sequence, simulation_hour,
                    balance_after_decimal, currency_code
                    FROM farm_finance_transactions WHERE farm_id = $farm
                    ORDER BY entry_sequence DESC LIMIT 1";
                lookup.Parameters.AddWithValue("$farm", farmId.Trim());
                await using var reader = await lookup.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    latestSequence = reader.GetInt64(0);
                    latestHour = reader.GetInt64(1);
                    currentBalance = decimal.Parse(reader.GetString(2), CultureInfo.InvariantCulture);
                    string existingCurrency = reader.GetString(3);
                    if (!string.Equals(existingCurrency, transaction.CurrencyCode, StringComparison.Ordinal))
                        throw new InvalidOperationException("Farm finance currency cannot change within a ledger.");
                    currencyCode = existingCurrency;
                }
                else latestSequence = 0;
            }

            if (transaction.RecordedAt.TotalHours < latestHour)
                throw new InvalidOperationException("Finance transactions must be appended chronologically.");

            decimal expectedBalance;
            if (transaction.Type == FinanceTransactionType.OpeningBalance)
            {
                if (latestSequence != 0)
                    throw new InvalidOperationException("Opening balance can only be the first ledger entry.");
                expectedBalance = transaction.Amount;
            }
            else if (IsIncome(transaction.Type))
            {
                expectedBalance = checked(currentBalance + transaction.Amount);
            }
            else if (IsExpense(transaction.Type))
            {
                if (transaction.Amount > currentBalance)
                    throw new InvalidOperationException("Insufficient farm funds.");
                expectedBalance = checked(currentBalance - transaction.Amount);
            }
            else
            {
                throw new ArgumentOutOfRangeException(nameof(transaction), "Unsupported finance transaction type.");
            }

            if (transaction.BalanceAfter != expectedBalance)
                throw new InvalidOperationException("Finance transaction balance does not match the persisted ledger.");

            await using (var insert = connection.CreateCommand())
            {
                insert.Transaction = (SqliteTransaction)dbTransaction;
                insert.CommandText = @"INSERT INTO farm_finance_transactions
                    (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
                     amount_decimal, currency_code, description, reference_code, balance_after_decimal)
                    VALUES ($farm, $sequence, $id, $hour, $type, $amount, $currency,
                            $description, $reference, $balance)";
                insert.Parameters.AddWithValue("$farm", farmId.Trim());
                insert.Parameters.AddWithValue("$sequence", latestSequence + 1);
                insert.Parameters.AddWithValue("$id", transaction.TransactionId.ToString("D"));
                insert.Parameters.AddWithValue("$hour", transaction.RecordedAt.TotalHours);
                insert.Parameters.AddWithValue("$type", (int)transaction.Type);
                insert.Parameters.AddWithValue("$amount", transaction.Amount.ToString(CultureInfo.InvariantCulture));
                insert.Parameters.AddWithValue("$currency", currencyCode);
                insert.Parameters.AddWithValue("$description", transaction.Description);
                insert.Parameters.AddWithValue("$reference",
                    string.IsNullOrWhiteSpace(transaction.ReferenceCode) ? (object)DBNull.Value : transaction.ReferenceCode);
                insert.Parameters.AddWithValue("$balance", transaction.BalanceAfter.ToString(CultureInfo.InvariantCulture));
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await dbTransaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Creates an income/expense entry using the latest persisted balance inside
        /// the same transaction, so callers cannot submit a stale calculated balance.
        /// </summary>
        public async Task<PersistedFinanceTransaction> RecordAsync(string farmId, SimulationTime at,
            FinanceTransactionType type, decimal amount, string description, string referenceCode,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Finance transaction amount must be positive.");
            if (string.IsNullOrWhiteSpace(description))
                throw new ArgumentException("Finance description is required.", nameof(description));
            if (string.IsNullOrWhiteSpace(referenceCode))
                throw new ArgumentException("A unique finance reference code is required.", nameof(referenceCode));
            if (!IsIncome(type) && !IsExpense(type))
                throw new ArgumentOutOfRangeException(nameof(type), "Only income and expense entries can be recorded here.");

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            long sequence;
            long latestHour;
            decimal currentBalance;
            string currencyCode;
            await using (var lookup = connection.CreateCommand())
            {
                lookup.Transaction = (SqliteTransaction)transaction;
                lookup.CommandText = @"SELECT entry_sequence, simulation_hour, balance_after_decimal, currency_code
                    FROM farm_finance_transactions WHERE farm_id = $farm
                    ORDER BY entry_sequence DESC LIMIT 1";
                lookup.Parameters.AddWithValue("$farm", farmId.Trim());
                await using var reader = await lookup.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    throw new InvalidOperationException("Farm opening balance must be recorded before transactions.");
                sequence = reader.GetInt64(0);
                latestHour = reader.GetInt64(1);
                currentBalance = decimal.Parse(reader.GetString(2), CultureInfo.InvariantCulture);
                currencyCode = reader.GetString(3);
            }

            if (at.TotalHours < latestHour)
                throw new InvalidOperationException("Finance transactions must be appended chronologically.");
            if (IsExpense(type) && amount > currentBalance)
                throw new InvalidOperationException("Insufficient farm funds.");

            decimal nextBalance = IsIncome(type)
                ? checked(currentBalance + amount)
                : checked(currentBalance - amount);
            Guid transactionId = Guid.NewGuid();
            string normalizedReference = referenceCode.Trim();

            await using (var insert = connection.CreateCommand())
            {
                insert.Transaction = (SqliteTransaction)transaction;
                insert.CommandText = @"INSERT INTO farm_finance_transactions
                    (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
                     amount_decimal, currency_code, description, reference_code, balance_after_decimal)
                    VALUES ($farm, $sequence, $id, $hour, $type, $amount, $currency,
                            $description, $reference, $balance)";
                insert.Parameters.AddWithValue("$farm", farmId.Trim());
                insert.Parameters.AddWithValue("$sequence", sequence + 1);
                insert.Parameters.AddWithValue("$id", transactionId.ToString("D"));
                insert.Parameters.AddWithValue("$hour", at.TotalHours);
                insert.Parameters.AddWithValue("$type", (int)type);
                insert.Parameters.AddWithValue("$amount", amount.ToString(CultureInfo.InvariantCulture));
                insert.Parameters.AddWithValue("$currency", currencyCode);
                insert.Parameters.AddWithValue("$description", description.Trim());
                insert.Parameters.AddWithValue("$reference", normalizedReference);
                insert.Parameters.AddWithValue("$balance", nextBalance.ToString(CultureInfo.InvariantCulture));
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return new PersistedFinanceTransaction(sequence + 1, transactionId, at, type, amount,
                currencyCode, description.Trim(), normalizedReference, nextBalance);
        }

        public async Task<IReadOnlyList<PersistedFinanceTransaction>> ReadAsync(string farmId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var entries = new List<PersistedFinanceTransaction>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT entry_sequence, transaction_id, simulation_hour,
                transaction_type, amount_decimal, currency_code, description, reference_code,
                balance_after_decimal FROM farm_finance_transactions
                WHERE farm_id = $farm ORDER BY entry_sequence";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var type = (FinanceTransactionType)reader.GetInt32(3);
                if (!Enum.IsDefined(typeof(FinanceTransactionType), type))
                    throw new InvalidOperationException("Database contains an unknown finance transaction type.");
                entries.Add(new PersistedFinanceTransaction(reader.GetInt64(0), Guid.Parse(reader.GetString(1)),
                    new SimulationTime(reader.GetInt64(2)), type,
                    decimal.Parse(reader.GetString(4), CultureInfo.InvariantCulture), reader.GetString(5),
                    reader.GetString(6), reader.IsDBNull(7) ? null : reader.GetString(7),
                    decimal.Parse(reader.GetString(8), CultureInfo.InvariantCulture)));
            }
            return entries.AsReadOnly();
        }

        public async Task<decimal> GetBalanceAsync(string farmId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT balance_after_decimal FROM farm_finance_transactions
                WHERE farm_id = $farm ORDER BY entry_sequence DESC LIMIT 1";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            return result == null || result == DBNull.Value ? 0m :
                decimal.Parse(Convert.ToString(result), CultureInfo.InvariantCulture);
        }

        private static bool IsIncome(FinanceTransactionType type) =>
            type == FinanceTransactionType.AnimalSale ||
            type == FinanceTransactionType.ProductionSale ||
            type == FinanceTransactionType.LoanDisbursement ||
            type == FinanceTransactionType.OtherIncome;

        private static bool IsExpense(FinanceTransactionType type) =>
            type == FinanceTransactionType.AnimalPurchase ||
            type == FinanceTransactionType.FeedPurchase ||
            type == FinanceTransactionType.Construction ||
            type == FinanceTransactionType.Equipment ||
            type == FinanceTransactionType.StaffWages ||
            type == FinanceTransactionType.Veterinary ||
            type == FinanceTransactionType.Research ||
            type == FinanceTransactionType.Competition ||
            type == FinanceTransactionType.LoanRepayment ||
            type == FinanceTransactionType.Tax ||
            type == FinanceTransactionType.OperatingCost ||
            type == FinanceTransactionType.OtherExpense;
    }
}
