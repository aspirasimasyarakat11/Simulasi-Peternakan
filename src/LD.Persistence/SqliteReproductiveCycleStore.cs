using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Durable mammalian gestation history. Avian reproduction remains in the
    /// individual egg/clutch stores and cannot be written through this store.
    /// </summary>
    public sealed class SqliteReproductiveCycleStore
    {
        private readonly SqliteDatabase _database;

        public SqliteReproductiveCycleStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task AppendAsync(string farmId, ReproductiveCycle cycle, ReproductionProfile profile,
            BreedingPolicy policy, CancellationToken cancellationToken = default)
        {
            ValidateFarmId(farmId);
            if (cycle == null) throw new ArgumentNullException(nameof(cycle));
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (policy == null) throw new ArgumentNullException(nameof(policy));
            if (cycle.CycleType != ReproductiveCycleType.Gestation)
                throw new InvalidOperationException("Only mammalian gestation cycles can be stored here.");
            if (cycle.SpeciesCode == "chicken" || cycle.SpeciesCode == "duck")
                throw new InvalidOperationException("Avian reproduction must use individual egg lifecycle records.");
            if (!cycle.SireId.HasValue)
                throw new InvalidOperationException("A mammalian gestation cycle requires a recorded sire.");
            if (cycle.Status != ReproductiveCycleStatus.InProgress)
                throw new InvalidOperationException("Only a newly started gestation cycle can be appended.");
            if (!string.Equals(profile.SpeciesCode, cycle.SpeciesCode, StringComparison.Ordinal) ||
                profile.CycleType != cycle.CycleType ||
                profile.DurationHours != cycle.DueAt.TotalHours - cycle.StartedAt.TotalHours ||
                profile.ExpectedOffspringMinimum != cycle.ExpectedOffspringMinimum ||
                profile.ExpectedOffspringMaximum != cycle.ExpectedOffspringMaximum)
                throw new InvalidOperationException("Gestation cycle schedule and offspring range must match the supplied species reproduction profile.");
            if (!string.Equals(policy.SpeciesCode, cycle.SpeciesCode, StringComparison.Ordinal) ||
                policy.MinimumFemaleAgeHours != profile.MinimumFemaleAgeHours ||
                policy.MinimumMaleAgeHours != profile.MinimumMaleAgeHours)
                throw new InvalidOperationException("Breeding policy must match the cycle species and profile minimum ages.");
            long recoveryHours = profile.RecoveryHours;

            await using var connection = await _database.OpenConnectionAsync(cancellationToken)
                .ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO mammalian_reproductive_cycles
                (cycle_id, farm_id, dam_id, sire_id, species_code, cycle_type, started_hour,
                 due_hour, expected_offspring_min, expected_offspring_max, recovery_hours,
                 status, outcome_reason, ended_hour, next_eligible_hour, created_at_utc,
                 minimum_female_age_hours, minimum_male_age_hours, maximum_female_age_hours,
                 maximum_male_age_hours, minimum_health_score, maximum_relationship_coefficient,
                 policy_snapshot_status)
                VALUES ($id, $farm, $dam, $sire, $species, $type, $started,
                 $due, $minimum, $maximum, $recovery, 1, NULL, NULL, NULL, $created,
                 $minFemaleAge, $minMaleAge, $maxFemaleAge, $maxMaleAge, $minHealth,
                 $maxRelationship, 'captured')";
            command.Parameters.AddWithValue("$id", cycle.CycleId.ToString("D"));
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$dam", cycle.DamId.ToString());
            command.Parameters.AddWithValue("$sire", cycle.SireId.Value.ToString());
            command.Parameters.AddWithValue("$species", cycle.SpeciesCode);
            command.Parameters.AddWithValue("$type", (int)cycle.CycleType);
            command.Parameters.AddWithValue("$started", cycle.StartedAt.TotalHours);
            command.Parameters.AddWithValue("$due", cycle.DueAt.TotalHours);
            command.Parameters.AddWithValue("$minimum", cycle.ExpectedOffspringMinimum);
            command.Parameters.AddWithValue("$maximum", cycle.ExpectedOffspringMaximum);
            command.Parameters.AddWithValue("$recovery", recoveryHours);
            command.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
            command.Parameters.AddWithValue("$minFemaleAge", policy.MinimumFemaleAgeHours);
            command.Parameters.AddWithValue("$minMaleAge", policy.MinimumMaleAgeHours);
            command.Parameters.AddWithValue("$maxFemaleAge", policy.MaximumFemaleAgeHours);
            command.Parameters.AddWithValue("$maxMaleAge", policy.MaximumMaleAgeHours);
            command.Parameters.AddWithValue("$minHealth", policy.MinimumHealthScore);
            command.Parameters.AddWithValue("$maxRelationship", policy.MaximumRelationshipCoefficient);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<PersistedMammalianReproductiveCycle>> ReadByFarmAsync(
            string farmId, CancellationToken cancellationToken = default)
        {
            ValidateFarmId(farmId);
            var result = new List<PersistedMammalianReproductiveCycle>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken)
                .ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = SelectSql + " WHERE farm_id = $farm ORDER BY started_hour, cycle_id";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                result.Add(ReadRecord(reader));
            return result.AsReadOnly();
        }

        public async Task<IReadOnlyList<PersistedMammalianReproductiveCycle>> ReadActiveByDamAsync(
            string farmId, AnimalId damId, CancellationToken cancellationToken = default)
        {
            ValidateFarmId(farmId);
            var result = new List<PersistedMammalianReproductiveCycle>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken)
                .ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = SelectSql + @" WHERE farm_id = $farm AND dam_id = $dam
                AND status = 1 ORDER BY started_hour, cycle_id";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$dam", damId.ToString());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                result.Add(ReadRecord(reader));
            return result.AsReadOnly();
        }

        public async Task<SimulationTime?> ReadNextEligibleAtAsync(string farmId, AnimalId damId,
            CancellationToken cancellationToken = default)
        {
            ValidateFarmId(farmId);
            await using var connection = await _database.OpenConnectionAsync(cancellationToken)
                .ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT MAX(next_eligible_hour)
                FROM mammalian_reproductive_cycles
                WHERE farm_id = $farm AND dam_id = $dam AND status = 2";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$dam", damId.ToString());
            object value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            return value == null || value == DBNull.Value
                ? (SimulationTime?)null : new SimulationTime(Convert.ToInt64(value));
        }

        public async Task CompleteAsync(string farmId, Guid cycleId, SimulationTime now,
            int actualOffspringCount, CancellationToken cancellationToken = default)
        {
            ValidateFarmId(farmId);
            if (cycleId == Guid.Empty) throw new ArgumentException("Cycle ID cannot be empty.", nameof(cycleId));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken)
                .ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken)
                .ConfigureAwait(false);
            var record = await ReadByIdAsync(connection, (SqliteTransaction)transaction,
                farmId.Trim(), cycleId, cancellationToken).ConfigureAwait(false);
            var cycle = RestoreInProgress(record);
            cycle.Complete(now, actualOffspringCount);
            long nextEligibleHour = checked(now.TotalHours + record.RecoveryHours);

            await using var command = connection.CreateCommand();
            command.Transaction = (SqliteTransaction)transaction;
            command.CommandText = @"UPDATE mammalian_reproductive_cycles
                SET status = 2, outcome_reason = $outcome, ended_hour = $ended,
                    next_eligible_hour = $eligible
                WHERE farm_id = $farm AND cycle_id = $id AND status = 1";
            command.Parameters.AddWithValue("$outcome", cycle.OutcomeReason);
            command.Parameters.AddWithValue("$ended", now.TotalHours);
            command.Parameters.AddWithValue("$eligible", nextEligibleHour);
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$id", cycleId.ToString("D"));
            int changed = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (changed != 1)
                throw new InvalidOperationException("Gestation cycle was already completed, aborted or changed concurrently.");
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task AbortAsync(string farmId, Guid cycleId, SimulationTime now,
            string reason, CancellationToken cancellationToken = default)
        {
            ValidateFarmId(farmId);
            if (cycleId == Guid.Empty) throw new ArgumentException("Cycle ID cannot be empty.", nameof(cycleId));
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Abort reason is required.", nameof(reason));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken)
                .ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken)
                .ConfigureAwait(false);
            var record = await ReadByIdAsync(connection, (SqliteTransaction)transaction,
                farmId.Trim(), cycleId, cancellationToken).ConfigureAwait(false);
            if (now < record.StartedAt)
                throw new ArgumentException("Abort time cannot precede cycle start.", nameof(now));
            var cycle = RestoreInProgress(record);
            cycle.Abort(reason);

            await using var command = connection.CreateCommand();
            command.Transaction = (SqliteTransaction)transaction;
            command.CommandText = @"UPDATE mammalian_reproductive_cycles
                SET status = 3, outcome_reason = $outcome, ended_hour = $ended,
                    next_eligible_hour = NULL
                WHERE farm_id = $farm AND cycle_id = $id AND status = 1";
            command.Parameters.AddWithValue("$outcome", cycle.OutcomeReason);
            command.Parameters.AddWithValue("$ended", now.TotalHours);
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$id", cycleId.ToString("D"));
            int changed = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (changed != 1)
                throw new InvalidOperationException("Gestation cycle was already completed, aborted or changed concurrently.");
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        private static readonly string SelectSql = @"SELECT cycle_id, farm_id, dam_id, sire_id,
            species_code, cycle_type, started_hour, due_hour, expected_offspring_min,
            expected_offspring_max, recovery_hours, status, outcome_reason, ended_hour,
            next_eligible_hour, minimum_female_age_hours, minimum_male_age_hours,
            maximum_female_age_hours, maximum_male_age_hours, minimum_health_score,
            maximum_relationship_coefficient, policy_snapshot_status
            FROM mammalian_reproductive_cycles";

        private static async Task<PersistedMammalianReproductiveCycle> ReadByIdAsync(
            SqliteConnection connection, SqliteTransaction transaction, string farmId,
            Guid cycleId, CancellationToken cancellationToken)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = SelectSql + " WHERE farm_id = $farm AND cycle_id = $id";
            command.Parameters.AddWithValue("$farm", farmId);
            command.Parameters.AddWithValue("$id", cycleId.ToString("D"));
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException("Gestation cycle was not found for this farm.");
            return ReadRecord(reader);
        }

        private static PersistedMammalianReproductiveCycle ReadRecord(SqliteDataReader reader)
        {
            AnimalId.TryParse(reader.GetString(2), out var damId);
            AnimalId.TryParse(reader.GetString(3), out var sireId);
            return new PersistedMammalianReproductiveCycle(Guid.Parse(reader.GetString(0)),
                reader.GetString(1), damId, sireId, reader.GetString(4),
                (ReproductiveCycleType)reader.GetInt32(5), new SimulationTime(reader.GetInt64(6)),
                new SimulationTime(reader.GetInt64(7)), reader.GetInt32(8), reader.GetInt32(9),
                reader.GetInt64(10), (ReproductiveCycleStatus)reader.GetInt32(11),
                reader.IsDBNull(12) ? null : reader.GetString(12),
                reader.IsDBNull(13) ? (SimulationTime?)null : new SimulationTime(reader.GetInt64(13)),
                reader.IsDBNull(14) ? (SimulationTime?)null : new SimulationTime(reader.GetInt64(14)),
                string.Equals(reader.GetString(21), "captured", StringComparison.Ordinal)
                    ? new MammalianBreedingPolicySnapshot(reader.GetInt64(15), reader.GetInt64(16),
                        reader.GetInt64(17), reader.GetInt64(18), reader.GetDouble(19), reader.GetDouble(20))
                    : null);
        }

        private static ReproductiveCycle RestoreInProgress(PersistedMammalianReproductiveCycle record)
        {
            if (record.Status != ReproductiveCycleStatus.InProgress)
                throw new InvalidOperationException("Only an in-progress gestation cycle can transition.");
            long duration = record.DueAt.TotalHours - record.StartedAt.TotalHours;
            return new ReproductiveCycle(record.CycleId, record.DamId, record.SpeciesCode,
                record.CycleType, record.StartedAt, duration, record.ExpectedOffspringMinimum,
                record.ExpectedOffspringMaximum, record.SireId);
        }

        private static void ValidateFarmId(string farmId)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
        }
    }
}
