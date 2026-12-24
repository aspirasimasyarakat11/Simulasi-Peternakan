using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>Append-only per-animal veterinary and care-cost history.</summary>
    public sealed class SqliteAnimalTreatmentStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAnimalTreatmentStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task AppendAsync(string farmId, AnimalTreatmentRecord treatment,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (treatment == null) throw new ArgumentNullException(nameof(treatment));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO animal_treatment_events
                (treatment_id, farm_id, animal_id, simulation_hour, treatment_code, description,
                 medication_or_service, provider, cost, currency_code, outcome_code, notes, recorded_at_utc, finance_reference_code)
                VALUES ($id, $farm, $animal, $hour, $code, $description, $service, $provider,
                 $cost, $currency, $outcome, $notes, $created, NULL)";
            command.Parameters.AddWithValue("$id", treatment.TreatmentId.ToString("D"));
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$animal", treatment.AnimalId.ToString());
            command.Parameters.AddWithValue("$hour", treatment.OccurredAt.TotalHours);
            command.Parameters.AddWithValue("$code", treatment.TreatmentCode);
            command.Parameters.AddWithValue("$description", treatment.Description);
            command.Parameters.AddWithValue("$service", (object)treatment.MedicationOrService ?? DBNull.Value);
            command.Parameters.AddWithValue("$provider", (object)treatment.Provider ?? DBNull.Value);
            command.Parameters.AddWithValue("$cost", treatment.Cost.ToString(CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$currency", treatment.CurrencyCode);
            command.Parameters.AddWithValue("$outcome", (object)treatment.OutcomeCode ?? DBNull.Value);
            command.Parameters.AddWithValue("$notes", (object)treatment.Notes ?? DBNull.Value);
            command.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }


        /// <summary>
        /// Records a treatment and, when it has a positive cost, debits the farm ledger
        /// in the same transaction. A failed debit leaves neither record behind.
        /// </summary>
        public async Task AppendAndSettleAsync(string farmId, AnimalTreatmentRecord treatment,
            string referenceCode, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (treatment == null) throw new ArgumentNullException(nameof(treatment));
            if (treatment.Cost > 0 && string.IsNullOrWhiteSpace(referenceCode))
                throw new ArgumentException("A finance reference code is required for a costed treatment.", nameof(referenceCode));

            string farm = farmId.Trim();
            string reference = string.IsNullOrWhiteSpace(referenceCode) ? null : referenceCode.Trim();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            if (treatment.Cost > 0)
            {
                long sequence;
                long latestHour;
                decimal balance;
                string ledgerCurrency;
                await using (var ledger = connection.CreateCommand())
                {
                    ledger.Transaction = (SqliteTransaction)transaction;
                    ledger.CommandText = @"SELECT entry_sequence, simulation_hour, balance_after_decimal, currency_code
                        FROM farm_finance_transactions WHERE farm_id = $farm
                        ORDER BY entry_sequence DESC LIMIT 1";
                    ledger.Parameters.AddWithValue("$farm", farm);
                    await using var reader = await ledger.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                    if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        throw new InvalidOperationException("Farm finance ledger is not initialized.");
                    sequence = reader.GetInt64(0);
                    latestHour = reader.GetInt64(1);
                    balance = decimal.Parse(reader.GetString(2), CultureInfo.InvariantCulture);
                    ledgerCurrency = reader.GetString(3);
                }

                if (!string.Equals(ledgerCurrency, treatment.CurrencyCode, StringComparison.Ordinal))
                    throw new InvalidOperationException("Treatment currency must match the farm finance ledger.");
                if (treatment.OccurredAt.TotalHours < latestHour)
                    throw new InvalidOperationException("Treatment cannot predate the latest farm finance transaction.");
                if (treatment.Cost > balance)
                    throw new InvalidOperationException("Insufficient farm funds for veterinary treatment.");

                decimal closingBalance = checked(balance - treatment.Cost);
                await InsertTreatmentAsync(connection, (SqliteTransaction)transaction, farm,
                    treatment, reference, cancellationToken).ConfigureAwait(false);

                await using var finance = connection.CreateCommand();
                finance.Transaction = (SqliteTransaction)transaction;
                finance.CommandText = @"INSERT INTO farm_finance_transactions
                    (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
                     amount_decimal, currency_code, description, reference_code, balance_after_decimal)
                    VALUES ($farm, $sequence, $id, $hour, $type, $amount, $currency,
                            $description, $reference, $balance)";
                finance.Parameters.AddWithValue("$farm", farm);
                finance.Parameters.AddWithValue("$sequence", checked(sequence + 1));
                finance.Parameters.AddWithValue("$id", Guid.NewGuid().ToString("D"));
                finance.Parameters.AddWithValue("$hour", treatment.OccurredAt.TotalHours);
                finance.Parameters.AddWithValue("$type", (int)FinanceTransactionType.Veterinary);
                finance.Parameters.AddWithValue("$amount", treatment.Cost.ToString(CultureInfo.InvariantCulture));
                finance.Parameters.AddWithValue("$currency", treatment.CurrencyCode);
                finance.Parameters.AddWithValue("$description", "Veterinary treatment: " + treatment.Description);
                finance.Parameters.AddWithValue("$reference", reference);
                finance.Parameters.AddWithValue("$balance", closingBalance.ToString(CultureInfo.InvariantCulture));
                await finance.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
            else
            {
                // Zero-cost care is kept in animal history without inventing a zero-value
                // finance row; the cash ledger only accepts positive amounts.
                await InsertTreatmentAsync(connection, (SqliteTransaction)transaction, farm,
                    treatment, null, cancellationToken).ConfigureAwait(false);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        private static async Task InsertTreatmentAsync(SqliteConnection connection,
            SqliteTransaction transaction, string farmId, AnimalTreatmentRecord treatment,
            string financeReferenceCode, CancellationToken cancellationToken)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"INSERT INTO animal_treatment_events
                (treatment_id, farm_id, animal_id, simulation_hour, treatment_code, description,
                 medication_or_service, provider, cost, currency_code, outcome_code, notes, recorded_at_utc, finance_reference_code)
                VALUES ($id, $farm, $animal, $hour, $code, $description, $service, $provider,
                 $cost, $currency, $outcome, $notes, $created, $financeReference)";
            command.Parameters.AddWithValue("$id", treatment.TreatmentId.ToString("D"));
            command.Parameters.AddWithValue("$farm", farmId);
            command.Parameters.AddWithValue("$animal", treatment.AnimalId.ToString());
            command.Parameters.AddWithValue("$hour", treatment.OccurredAt.TotalHours);
            command.Parameters.AddWithValue("$code", treatment.TreatmentCode);
            command.Parameters.AddWithValue("$description", treatment.Description);
            command.Parameters.AddWithValue("$service", (object)treatment.MedicationOrService ?? DBNull.Value);
            command.Parameters.AddWithValue("$provider", (object)treatment.Provider ?? DBNull.Value);
            command.Parameters.AddWithValue("$cost", treatment.Cost.ToString(CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$currency", treatment.CurrencyCode);
            command.Parameters.AddWithValue("$outcome", (object)treatment.OutcomeCode ?? DBNull.Value);
            command.Parameters.AddWithValue("$notes", (object)treatment.Notes ?? DBNull.Value);
            command.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
            command.Parameters.AddWithValue("$financeReference", (object)financeReferenceCode ?? DBNull.Value);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<AnimalTreatmentRecord>> ReadByAnimalAsync(
            AnimalId animalId, CancellationToken cancellationToken = default)
        {
            var result = new List<AnimalTreatmentRecord>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT treatment_id, simulation_hour, treatment_code, description,
                cost, currency_code, medication_or_service, provider, outcome_code, notes
                FROM animal_treatment_events WHERE animal_id = $animal
                ORDER BY simulation_hour, treatment_id";
            command.Parameters.AddWithValue("$animal", animalId.ToString());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                result.Add(new AnimalTreatmentRecord(Guid.Parse(reader.GetString(0)), animalId,
                    new SimulationTime(reader.GetInt64(1)), reader.GetString(2), reader.GetString(3),
                    decimal.Parse(reader.GetString(4), CultureInfo.InvariantCulture), reader.GetString(5),
                    reader.IsDBNull(6) ? null : reader.GetString(6),
                    reader.IsDBNull(7) ? null : reader.GetString(7),
                    reader.IsDBNull(8) ? null : reader.GetString(8),
                    reader.IsDBNull(9) ? null : reader.GetString(9)));
            return result.AsReadOnly();
        }

        public async Task<IReadOnlyList<AnimalTreatmentRecord>> ReadByAnimalAndFarmAsync(
            AnimalId animalId, string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var result = new List<AnimalTreatmentRecord>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT treatment_id, simulation_hour, treatment_code, description,
                cost, currency_code, medication_or_service, provider, outcome_code, notes
                FROM animal_treatment_events WHERE animal_id = $animal AND farm_id = $farm
                ORDER BY simulation_hour, treatment_id";
            command.Parameters.AddWithValue("$animal", animalId.ToString());
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                result.Add(new AnimalTreatmentRecord(Guid.Parse(reader.GetString(0)), animalId,
                    new SimulationTime(reader.GetInt64(1)), reader.GetString(2), reader.GetString(3),
                    decimal.Parse(reader.GetString(4), CultureInfo.InvariantCulture), reader.GetString(5),
                    reader.IsDBNull(6) ? null : reader.GetString(6),
                    reader.IsDBNull(7) ? null : reader.GetString(7),
                    reader.IsDBNull(8) ? null : reader.GetString(8),
                    reader.IsDBNull(9) ? null : reader.GetString(9)));
            return result.AsReadOnly();
        }

    }
}