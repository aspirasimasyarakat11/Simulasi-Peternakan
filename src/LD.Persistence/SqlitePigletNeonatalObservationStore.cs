using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>Append-only SQLite store for observed piglet neonatal care events.</summary>
    public sealed class SqlitePigletNeonatalObservationStore
    {
        private readonly SqliteDatabase _database;

        public SqlitePigletNeonatalObservationStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task RecordAsync(PigletNeonatalObservation observation,
            CancellationToken cancellationToken = default)
        {
            if (observation == null) throw new ArgumentNullException(nameof(observation));
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO piglet_neonatal_observations
                (piglet_id, farm_id, birth_hour, recorded_hour, birth_weight_kg,
                 vigor_observation_code, first_colostrum_hour, colostrum_volume_ml,
                 colostrum_brix_percent, nursing_dam_id, survival_observation_code,
                 mortality_reason, notes, created_at_utc)
                VALUES ($piglet, $farm, $birth, $recorded, $weight, $vigor,
                 $colostrumAt, $volume, $brix, $nursingDam, $survival, $reason, $notes, $created)";
            command.Parameters.AddWithValue("$piglet", observation.PigletId.ToString());
            command.Parameters.AddWithValue("$farm", observation.FarmId);
            command.Parameters.AddWithValue("$birth", observation.BirthAt.TotalHours);
            command.Parameters.AddWithValue("$recorded", observation.RecordedAt.TotalHours);
            command.Parameters.AddWithValue("$weight", Db(observation.BirthWeightKg));
            command.Parameters.AddWithValue("$vigor", observation.VigorObservationCode);
            command.Parameters.AddWithValue("$colostrumAt", observation.FirstColostrumAt.HasValue
                ? (object)observation.FirstColostrumAt.Value.TotalHours : DBNull.Value);
            command.Parameters.AddWithValue("$volume", Db(observation.ColostrumVolumeMl));
            command.Parameters.AddWithValue("$brix", Db(observation.ColostrumBrixPercent));
            command.Parameters.AddWithValue("$nursingDam", observation.NursingDamId.HasValue
                ? (object)observation.NursingDamId.Value.ToString() : DBNull.Value);
            command.Parameters.AddWithValue("$survival", observation.SurvivalObservationCode);
            command.Parameters.AddWithValue("$reason", (object)observation.MortalityReason ?? DBNull.Value);
            command.Parameters.AddWithValue("$notes", (object)observation.Notes ?? DBNull.Value);
            command.Parameters.AddWithValue("$created", observation.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<PigletNeonatalObservation>> ReadByFarmAsync(string farmId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId)) throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var results = new List<PigletNeonatalObservation>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT piglet_id, nursing_dam_id, farm_id, birth_hour,
                recorded_hour, birth_weight_kg, vigor_observation_code, first_colostrum_hour,
                colostrum_volume_ml, colostrum_brix_percent, survival_observation_code,
                mortality_reason, notes, created_at_utc
                FROM piglet_neonatal_observations WHERE farm_id = $farm
                ORDER BY recorded_hour, observation_id";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                results.Add(new PigletNeonatalObservation(
                    ParseAnimalId(reader.GetString(0)),
                    reader.IsDBNull(1) ? (AnimalId?)null : ParseAnimalId(reader.GetString(1)),
                    reader.GetString(2), new SimulationTime(reader.GetInt64(3)),
                    new SimulationTime(reader.GetInt64(4)), NullableDouble(reader, 5),
                    reader.GetString(6), reader.IsDBNull(7) ? (SimulationTime?)null :
                        new SimulationTime(reader.GetInt64(7)), NullableDouble(reader, 8),
                    NullableDouble(reader, 9), reader.GetString(10),
                    reader.IsDBNull(11) ? null : reader.GetString(11),
                    reader.IsDBNull(12) ? null : reader.GetString(12),
                    DateTimeOffset.Parse(reader.GetString(13), CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind)));
            }
            return results.AsReadOnly();
        }

        private static object Db(double? value) => value.HasValue ? (object)value.Value : DBNull.Value;
        private static double? NullableDouble(SqliteDataReader reader, int ordinal) =>
            reader.IsDBNull(ordinal) ? (double?)null : reader.GetDouble(ordinal);
        private static AnimalId ParseAnimalId(string value)
        {
            if (!AnimalId.TryParse(value, out var id))
                throw new InvalidOperationException("Database contains an invalid animal identifier.");
            return id;
        }
    }
}
