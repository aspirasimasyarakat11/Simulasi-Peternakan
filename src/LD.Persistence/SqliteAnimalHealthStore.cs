using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Persists longitudinal condition and explicit clinical observations. Both streams
    /// are immutable and scoped to the farm that owns the animal at recording time.
    /// </summary>
    public sealed class SqliteAnimalHealthStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAnimalHealthStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task AppendConditionAsync(string farmId, AnimalConditionSnapshot snapshot,
            CancellationToken cancellationToken = default)
        {
            ValidateFarmId(farmId);
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO animal_condition_snapshots
                (farm_id, animal_id, simulation_hour, live_weight_kg, body_condition_score,
                 health_score, hydration_score, stress_score, recorded_at_utc)
                VALUES ($farm, $animal, $hour, $weight, $body, $health, $hydration, $stress, $created)";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$animal", snapshot.AnimalId.ToString());
            command.Parameters.AddWithValue("$hour", snapshot.ObservedAt.TotalHours);
            command.Parameters.AddWithValue("$weight", snapshot.LiveWeightKg);
            command.Parameters.AddWithValue("$body", snapshot.BodyConditionScore);
            command.Parameters.AddWithValue("$health", snapshot.HealthScore);
            command.Parameters.AddWithValue("$hydration", snapshot.HydrationScore);
            command.Parameters.AddWithValue("$stress", snapshot.StressScore);
            command.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<PersistedAnimalConditionSnapshot>> ReadConditionsByAnimalAsync(
            AnimalId animalId, CancellationToken cancellationToken = default)
        {
            var result = new List<PersistedAnimalConditionSnapshot>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT farm_id, simulation_hour, live_weight_kg,
                body_condition_score, health_score, hydration_score, stress_score
                FROM animal_condition_snapshots WHERE animal_id = $animal
                ORDER BY simulation_hour";
            command.Parameters.AddWithValue("$animal", animalId.ToString());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                result.Add(new PersistedAnimalConditionSnapshot(reader.GetString(0), animalId,
                    new SimulationTime(reader.GetInt64(1)), reader.GetDouble(2), reader.GetDouble(3),
                    reader.GetDouble(4), reader.GetDouble(5), reader.GetDouble(6)));
            return result.AsReadOnly();
        }

        public async Task AppendObservationAsync(string farmId, HealthObservation observation,
            CancellationToken cancellationToken = default)
        {
            ValidateFarmId(farmId);
            if (observation == null) throw new ArgumentNullException(nameof(observation));
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO animal_health_observations
                (observation_id, farm_id, animal_id, simulation_hour, sign_code, severity,
                 notes, recorded_by, recorded_at_utc)
                VALUES ($id, $farm, $animal, $hour, $sign, $severity, $notes, $by, $created)";
            command.Parameters.AddWithValue("$id", observation.ObservationId.ToString("D"));
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$animal", observation.AnimalId.ToString());
            command.Parameters.AddWithValue("$hour", observation.ObservedAt.TotalHours);
            command.Parameters.AddWithValue("$sign", observation.SignCode);
            command.Parameters.AddWithValue("$severity", observation.Severity);
            command.Parameters.AddWithValue("$notes", (object)observation.Notes ?? DBNull.Value);
            command.Parameters.AddWithValue("$by", (object)observation.RecordedBy ?? DBNull.Value);
            command.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<PersistedHealthObservation>> ReadObservationsByAnimalAsync(
            AnimalId animalId, CancellationToken cancellationToken = default)
        {
            var result = new List<PersistedHealthObservation>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT observation_id, farm_id, simulation_hour,
                sign_code, severity, notes, recorded_by
                FROM animal_health_observations WHERE animal_id = $animal
                ORDER BY simulation_hour, observation_id";
            command.Parameters.AddWithValue("$animal", animalId.ToString());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                result.Add(new PersistedHealthObservation(Guid.Parse(reader.GetString(0)),
                    reader.GetString(1), animalId, new SimulationTime(reader.GetInt64(2)),
                    reader.GetString(3), reader.GetInt32(4),
                    reader.IsDBNull(5) ? null : reader.GetString(5),
                    reader.IsDBNull(6) ? null : reader.GetString(6)));
            return result.AsReadOnly();
        }

        private static void ValidateFarmId(string farmId)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
        }
    }
}
