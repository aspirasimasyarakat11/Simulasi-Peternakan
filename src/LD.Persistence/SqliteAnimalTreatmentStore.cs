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
                 medication_or_service, provider, cost, currency_code, outcome_code, notes, recorded_at_utc)
                VALUES ($id, $farm, $animal, $hour, $code, $description, $service, $provider,
                 $cost, $currency, $outcome, $notes, $created)";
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
    }
}