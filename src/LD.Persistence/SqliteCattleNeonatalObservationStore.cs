using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>Append-only SQLite persistence for observed calf neonatal data.</summary>
    public sealed class SqliteCattleNeonatalObservationStore
    {
        private readonly SqliteDatabase _database;

        public SqliteCattleNeonatalObservationStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task RecordAsync(CattleNeonatalObservation observation,
            CancellationToken cancellationToken = default)
        {
            if (observation == null) throw new ArgumentNullException(nameof(observation));
            await using var connection = await _database.OpenConnectionAsync(cancellationToken)
                .ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO cattle_neonatal_records
                (calf_id, farm_id, birth_hour, recorded_hour, birth_weight_kg,
                 vigor_observation_code, calving_assistance_code, first_standing_hour,
                 first_colostrum_hour, colostrum_volume_ml, colostrum_brix_percent,
                 notes, created_at_utc)
                VALUES ($calf, $farm, $birth, $recorded, $weight, $vigor, $assistance,
                 $standing, $colostrumAt, $volume, $brix, $notes, $created)";
            command.Parameters.AddWithValue("$calf", observation.CalfId.ToString());
            command.Parameters.AddWithValue("$farm", observation.FarmId);
            command.Parameters.AddWithValue("$birth", observation.BirthAt.TotalHours);
            command.Parameters.AddWithValue("$recorded", observation.RecordedAt.TotalHours);
            command.Parameters.AddWithValue("$weight", (object)observation.BirthWeightKg ?? DBNull.Value);
            command.Parameters.AddWithValue("$vigor", observation.VigorObservationCode);
            command.Parameters.AddWithValue("$assistance", observation.CalvingAssistanceCode);
            command.Parameters.AddWithValue("$standing", observation.FirstStandingAt.HasValue
                ? (object)observation.FirstStandingAt.Value.TotalHours : DBNull.Value);
            command.Parameters.AddWithValue("$colostrumAt", observation.FirstColostrumAt.HasValue
                ? (object)observation.FirstColostrumAt.Value.TotalHours : DBNull.Value);
            command.Parameters.AddWithValue("$volume", (object)observation.ColostrumVolumeMl ?? DBNull.Value);
            command.Parameters.AddWithValue("$brix", (object)observation.ColostrumBrixPercent ?? DBNull.Value);
            command.Parameters.AddWithValue("$notes", (object)observation.Notes ?? DBNull.Value);
            command.Parameters.AddWithValue("$created", observation.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<CattleNeonatalObservation>> ReadByFarmAsync(string farmId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var records = new List<CattleNeonatalObservation>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken)
                .ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT calf_id, farm_id, birth_hour, recorded_hour,
                birth_weight_kg, vigor_observation_code, calving_assistance_code,
                first_standing_hour, first_colostrum_hour, colostrum_volume_ml,
                colostrum_brix_percent, notes, created_at_utc
                FROM cattle_neonatal_records WHERE farm_id = $farm
                ORDER BY birth_hour, calf_id";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken)
                .ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                if (!AnimalId.TryParse(reader.GetString(0), out var calfId))
                    throw new InvalidOperationException("Persisted calf ID is invalid.");
                records.Add(new CattleNeonatalObservation(calfId, reader.GetString(1),
                    new SimulationTime(reader.GetInt64(2)), new SimulationTime(reader.GetInt64(3)),
                    reader.IsDBNull(4) ? (double?)null : reader.GetDouble(4),
                    reader.GetString(5), reader.GetString(6),
                    reader.IsDBNull(7) ? (SimulationTime?)null : new SimulationTime(reader.GetInt64(7)),
                    reader.IsDBNull(8) ? (SimulationTime?)null : new SimulationTime(reader.GetInt64(8)),
                    reader.IsDBNull(9) ? (double?)null : reader.GetDouble(9),
                    reader.IsDBNull(10) ? (double?)null : reader.GetDouble(10),
                    reader.IsDBNull(11) ? null : reader.GetString(11),
                    DateTimeOffset.Parse(reader.GetString(12), CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind)));
            }
            return records.AsReadOnly();
        }
    }
}
