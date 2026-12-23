using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    public sealed class PersistedAvianLayingSchedule
    {
        public string FarmId { get; }
        public AnimalId DamId { get; }
        public string SpeciesCode { get; }
        public AvianLayingSchedule Schedule { get; }
        public DateTimeOffset CreatedAtUtc { get; }
        public DateTimeOffset UpdatedAtUtc { get; }

        internal PersistedAvianLayingSchedule(string farmId, AnimalId damId,
            string speciesCode, AvianLayingSchedule schedule,
            DateTimeOffset createdAtUtc, DateTimeOffset updatedAtUtc)
        {
            FarmId = farmId;
            DamId = damId;
            SpeciesCode = speciesCode;
            Schedule = schedule;
            CreatedAtUtc = createdAtUtc;
            UpdatedAtUtc = updatedAtUtc;
        }
    }

    public sealed class PersistedAvianLayingAttempt
    {
        public Guid AttemptId { get; }
        public string FarmId { get; }
        public AnimalId DamId { get; }
        public string SpeciesCode { get; }
        public AvianLayingAttempt Attempt { get; }
        public DateTimeOffset RecordedAtUtc { get; }

        internal PersistedAvianLayingAttempt(Guid attemptId, string farmId,
            AnimalId damId, string speciesCode, AvianLayingAttempt attempt,
            DateTimeOffset recordedAtUtc)
        {
            AttemptId = attemptId;
            FarmId = farmId;
            DamId = damId;
            SpeciesCode = speciesCode;
            Attempt = attempt;
            RecordedAtUtc = recordedAtUtc;
        }
    }

    /// <summary>
    /// Persists the per-bird laying clock and each due attempt atomically with newly laid eggs.
    /// A batch cannot partially advance the schedule or lose a skipped laying opportunity.
    /// </summary>
    public sealed class SqliteAvianLayingScheduleStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAvianLayingScheduleStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task CreateAsync(string farmId, AvianLayingSchedule schedule,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (schedule == null) throw new ArgumentNullException(nameof(schedule));
            if (schedule.LastAttemptAt.HasValue || schedule.EggsLaid != 0 || schedule.AttemptsSkipped != 0)
                throw new ArgumentException("Only a new, unprocessed laying schedule can be created.", nameof(schedule));

            string now = UtcNow();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO avian_laying_schedules
                (farm_id, dam_id, species_code, next_lay_hour, last_attempt_hour,
                 eggs_laid, attempts_skipped, created_at_utc, updated_at_utc)
                VALUES ($farm, $dam, $species, $next, NULL, 0, 0, $created, $updated)";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$dam", schedule.DamId.ToString());
            command.Parameters.AddWithValue("$species", schedule.SpeciesCode);
            command.Parameters.AddWithValue("$next", schedule.NextLayAt.TotalHours);
            command.Parameters.AddWithValue("$created", now);
            command.Parameters.AddWithValue("$updated", now);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public Task PersistAttemptsAsync(string farmId, Guid clutchId,
            AvianLayingSchedule updatedSchedule, IReadOnlyList<AvianLayingAttempt> attempts,
            IReadOnlyList<AvianEgg> newlyLaidEggs,
            IReadOnlyList<AnimalProductionRecord> productionRecords = null,
            CancellationToken cancellationToken = default)
        {
            return PersistAttemptsCoreAsync(farmId, clutchId, null, updatedSchedule,
                attempts, newlyLaidEggs, productionRecords, cancellationToken);
        }

        public Task PersistAttemptsWithClutchAsync(string farmId, AvianEggClutch clutch,
            AvianLayingSchedule updatedSchedule, IReadOnlyList<AvianLayingAttempt> attempts,
            IReadOnlyList<AvianEgg> newlyLaidEggs,
            IReadOnlyList<AnimalProductionRecord> productionRecords,
            CancellationToken cancellationToken = default)
        {
            if (clutch == null) throw new ArgumentNullException(nameof(clutch));
            return PersistAttemptsCoreAsync(farmId, clutch.ClutchId, clutch, updatedSchedule,
                attempts, newlyLaidEggs, productionRecords, cancellationToken);
        }

        private async Task PersistAttemptsCoreAsync(string farmId, Guid clutchId,
            AvianEggClutch clutchToCreate, AvianLayingSchedule updatedSchedule,
            IReadOnlyList<AvianLayingAttempt> attempts, IReadOnlyList<AvianEgg> newlyLaidEggs,
            IReadOnlyList<AnimalProductionRecord> productionRecords,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (updatedSchedule == null) throw new ArgumentNullException(nameof(updatedSchedule));
            if (attempts == null) throw new ArgumentNullException(nameof(attempts));
            if (newlyLaidEggs == null) throw new ArgumentNullException(nameof(newlyLaidEggs));
            if (newlyLaidEggs.Count > 0 && clutchId == Guid.Empty)
                throw new ArgumentException("Clutch ID cannot be empty when eggs are laid.", nameof(clutchId));
            if (clutchToCreate != null &&
                (clutchToCreate.DamId != updatedSchedule.DamId ||
                 clutchToCreate.SpeciesCode != updatedSchedule.SpeciesCode ||
                 clutchToCreate.Eggs.Count != newlyLaidEggs.Count ||
                 newlyLaidEggs.Count == 0))
                throw new ArgumentException("New clutch must contain exactly the newly laid eggs for this schedule.", nameof(clutchToCreate));
            productionRecords = productionRecords ?? Array.Empty<AnimalProductionRecord>();
            if (productionRecords.Count != newlyLaidEggs.Count)
                throw new ArgumentException("Every newly laid egg requires one matching production record.", nameof(productionRecords));
            var eggsById = new Dictionary<Guid, AvianEgg>();
            foreach (var egg in newlyLaidEggs)
            {
                if (egg == null) throw new ArgumentException("Egg collection cannot contain null.", nameof(newlyLaidEggs));
                if (!eggsById.TryAdd(egg.EggId, egg))
                    throw new ArgumentException("Egg collection contains duplicate IDs.", nameof(newlyLaidEggs));
            }

            string now = UtcNow();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            long nextDue;
            int eggsLaid;
            int attemptsSkipped;
            string storedSpecies;
            await using (var read = connection.CreateCommand())
            {
                read.Transaction = (SqliteTransaction)transaction;
                read.CommandText = @"SELECT species_code, next_lay_hour, eggs_laid, attempts_skipped
                    FROM avian_laying_schedules WHERE farm_id=$farm AND dam_id=$dam";
                read.Parameters.AddWithValue("$farm", farmId.Trim());
                read.Parameters.AddWithValue("$dam", updatedSchedule.DamId.ToString());
                await using var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    throw new InvalidOperationException("Laying schedule does not exist in this farm.");
                storedSpecies = reader.GetString(0);
                nextDue = reader.GetInt64(1);
                eggsLaid = reader.GetInt32(2);
                attemptsSkipped = reader.GetInt32(3);
            }

            if (!string.Equals(storedSpecies, updatedSchedule.SpeciesCode, StringComparison.Ordinal))
                throw new InvalidOperationException("Persisted and in-memory laying schedule species differ.");

            if (clutchToCreate != null)
            {
                await using var createClutch = connection.CreateCommand();
                createClutch.Transaction = (SqliteTransaction)transaction;
                createClutch.CommandText = @"INSERT INTO avian_egg_clutches
                    (clutch_id, farm_id, dam_id, species_code, started_hour, created_at_utc)
                    VALUES ($clutch, $farm, $dam, $species, $started, $created)";
                createClutch.Parameters.AddWithValue("$clutch", clutchId.ToString("D"));
                createClutch.Parameters.AddWithValue("$farm", farmId.Trim());
                createClutch.Parameters.AddWithValue("$dam", clutchToCreate.DamId.ToString());
                createClutch.Parameters.AddWithValue("$species", clutchToCreate.SpeciesCode);
                createClutch.Parameters.AddWithValue("$started", clutchToCreate.StartedAt.TotalHours);
                createClutch.Parameters.AddWithValue("$created", UtcNow());
                await createClutch.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            var consumedEggIds = new HashSet<Guid>();
            long? lastAttempt = null;
            foreach (var attempt in attempts)
            {
                if (attempt == null) throw new ArgumentException("Attempt collection cannot contain null.", nameof(attempts));
                if (attempt.ScheduledAt.TotalHours != nextDue)
                    throw new InvalidOperationException("Laying attempt is out of order or does not match the persisted next due time.");

                Guid? eggId = attempt.EggId;
                if (attempt.EggLaid)
                {
                    if (!eggId.HasValue || !eggsById.TryGetValue(eggId.Value, out var egg))
                        throw new InvalidOperationException("Laid attempt must reference one of the supplied new eggs.");
                    if (egg.Status != AvianEggStatus.Laid || egg.DamId != updatedSchedule.DamId ||
                        egg.SpeciesCode != updatedSchedule.SpeciesCode ||
                        egg.LaidAt != attempt.ScheduledAt)
                        throw new InvalidOperationException("New egg identity and laying time must match its schedule attempt.");

                    await InsertEggAsync(connection, (SqliteTransaction)transaction,
                        farmId.Trim(), clutchId, egg, now, cancellationToken).ConfigureAwait(false);
                    consumedEggIds.Add(egg.EggId);
                    eggsLaid = checked(eggsLaid + 1);
                }
                else
                {
                    attemptsSkipped = checked(attemptsSkipped + 1);
                }

                await using (var insertAttempt = connection.CreateCommand())
                {
                    insertAttempt.Transaction = (SqliteTransaction)transaction;
                    insertAttempt.CommandText = @"INSERT INTO avian_laying_attempts
                        (attempt_id, farm_id, dam_id, species_code, scheduled_hour,
                         interval_hours, laid, egg_id, recorded_at_utc)
                        VALUES ($id, $farm, $dam, $species, $scheduled, $interval, $laid, $egg, $recorded)";
                    insertAttempt.Parameters.AddWithValue("$id", Guid.NewGuid().ToString("D"));
                    insertAttempt.Parameters.AddWithValue("$farm", farmId.Trim());
                    insertAttempt.Parameters.AddWithValue("$dam", updatedSchedule.DamId.ToString());
                    insertAttempt.Parameters.AddWithValue("$species", updatedSchedule.SpeciesCode);
                    insertAttempt.Parameters.AddWithValue("$scheduled", attempt.ScheduledAt.TotalHours);
                    insertAttempt.Parameters.AddWithValue("$interval", attempt.IntervalHours);
                    insertAttempt.Parameters.AddWithValue("$laid", attempt.EggLaid ? 1 : 0);
                    insertAttempt.Parameters.AddWithValue("$egg", eggId.HasValue ? (object)eggId.Value.ToString("D") : DBNull.Value);
                    insertAttempt.Parameters.AddWithValue("$recorded", now);
                    await insertAttempt.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }

                long next = checked(nextDue + attempt.IntervalHours);
                await using (var update = connection.CreateCommand())
                {
                    update.Transaction = (SqliteTransaction)transaction;
                    update.CommandText = @"UPDATE avian_laying_schedules SET
                        next_lay_hour=$next, last_attempt_hour=$last,
                        eggs_laid=$eggs, attempts_skipped=$skipped, updated_at_utc=$updated
                        WHERE farm_id=$farm AND dam_id=$dam";
                    update.Parameters.AddWithValue("$next", next);
                    update.Parameters.AddWithValue("$last", attempt.ScheduledAt.TotalHours);
                    update.Parameters.AddWithValue("$eggs", eggsLaid);
                    update.Parameters.AddWithValue("$skipped", attemptsSkipped);
                    update.Parameters.AddWithValue("$updated", now);
                    update.Parameters.AddWithValue("$farm", farmId.Trim());
                    update.Parameters.AddWithValue("$dam", updatedSchedule.DamId.ToString());
                    if (await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
                        throw new InvalidOperationException("Laying schedule update did not affect exactly one record.");
                }
                nextDue = next;
                lastAttempt = attempt.ScheduledAt.TotalHours;
            }

            if (consumedEggIds.Count != eggsById.Count)
                throw new InvalidOperationException("Every supplied egg must correspond to exactly one laid schedule attempt.");
            if (updatedSchedule.NextLayAt.TotalHours != nextDue ||
                updatedSchedule.LastAttemptAt?.TotalHours != lastAttempt ||
                updatedSchedule.EggsLaid != eggsLaid ||
                updatedSchedule.AttemptsSkipped != attemptsSkipped)
                throw new InvalidOperationException("Persisted attempts do not reproduce the updated in-memory laying schedule.");

            var eggsByHour = newlyLaidEggs.ToDictionary(egg => egg.LaidAt.TotalHours);
            foreach (var record in productionRecords)
            {
                if (record == null || record.AnimalId != updatedSchedule.DamId ||
                    record.OutputType != ProductionOutputType.Egg || record.Quantity != 1 ||
                    !string.Equals(record.UnitCode, "egg", StringComparison.Ordinal) ||
                    !string.Equals(record.LotId, clutchId.ToString("N"), StringComparison.Ordinal) ||
                    !eggsByHour.ContainsKey(record.RecordedAt.TotalHours))
                    throw new InvalidOperationException("Egg production record must match one laid egg, its dam, time, and clutch lot.");

                await using var production = connection.CreateCommand();
                production.Transaction = (SqliteTransaction)transaction;
                production.CommandText = @"INSERT INTO animal_production_records
                    (record_id, farm_id, animal_id, simulation_hour, output_type, quantity,
                     unit_code, quality_score, lot_id, production_stage_code, notes, recorded_at_utc)
                    VALUES ($record, $farm, $animal, $hour, $type, $quantity, $unit,
                            $quality, $lot, $stage, $notes, $recorded)";
                production.Parameters.AddWithValue("$record", record.RecordId.ToString("D"));
                production.Parameters.AddWithValue("$farm", farmId.Trim());
                production.Parameters.AddWithValue("$animal", record.AnimalId.ToString());
                production.Parameters.AddWithValue("$hour", record.RecordedAt.TotalHours);
                production.Parameters.AddWithValue("$type", (int)record.OutputType);
                production.Parameters.AddWithValue("$quantity", record.Quantity);
                production.Parameters.AddWithValue("$unit", record.UnitCode);
                production.Parameters.AddWithValue("$quality", record.QualityScore);
                production.Parameters.AddWithValue("$lot", (object)record.LotId ?? DBNull.Value);
                production.Parameters.AddWithValue("$stage", (object)record.ProductionStageCode ?? DBNull.Value);
                production.Parameters.AddWithValue("$notes", (object)record.Notes ?? DBNull.Value);
                production.Parameters.AddWithValue("$recorded", now);
                await production.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<PersistedAvianLayingSchedule> ReadAsync(string farmId, AnimalId damId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT species_code, next_lay_hour, last_attempt_hour,
                eggs_laid, attempts_skipped, created_at_utc, updated_at_utc
                FROM avian_laying_schedules WHERE farm_id=$farm AND dam_id=$dam";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$dam", damId.ToString());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) return null;
            string species = reader.GetString(0);
            var next = new SimulationTime(reader.GetInt64(1));
            SimulationTime? last = reader.IsDBNull(2) ? (SimulationTime?)null : new SimulationTime(reader.GetInt64(2));
            int laid = reader.GetInt32(3);
            int skipped = reader.GetInt32(4);
            var schedule = AvianLayingSchedule.Restore(damId, species, next, last, laid, skipped);
            return new PersistedAvianLayingSchedule(farmId.Trim(), damId, species, schedule,
                ParseTimestamp(reader.GetString(5)), ParseTimestamp(reader.GetString(6)));
        }

        public async Task<IReadOnlyList<PersistedAvianLayingAttempt>> ReadAttemptsAsync(
            string farmId, AnimalId damId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var attempts = new List<PersistedAvianLayingAttempt>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT attempt_id, species_code, scheduled_hour,
                interval_hours, laid, egg_id, recorded_at_utc
                FROM avian_laying_attempts WHERE farm_id=$farm AND dam_id=$dam
                ORDER BY scheduled_hour";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$dam", damId.ToString());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                Guid? eggId = reader.IsDBNull(5) ? (Guid?)null : Guid.Parse(reader.GetString(5));
                var attempt = new AvianLayingAttempt(new SimulationTime(reader.GetInt64(2)),
                    reader.GetInt64(3), reader.GetInt32(4) == 1, eggId);
                attempts.Add(new PersistedAvianLayingAttempt(Guid.Parse(reader.GetString(0)),
                    farmId.Trim(), damId, reader.GetString(1), attempt,
                    ParseTimestamp(reader.GetString(6))));
            }
            return attempts.AsReadOnly();
        }

        private static async Task InsertEggAsync(SqliteConnection connection,
            SqliteTransaction transaction, string farmId, Guid clutchId, AvianEgg egg,
            string now, CancellationToken cancellationToken)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"INSERT INTO avian_eggs
                (egg_id, farm_id, clutch_id, dam_id, species_code, laid_hour, sire_id,
                 status_code, incubation_started_hour, due_hour, last_candled_hour,
                 last_embryo_viability, hatchling_id, outcome_reason, last_event_hour,
                 created_at_utc, updated_at_utc)
                VALUES ($egg, $farm, $clutch, $dam, $species, $laid, NULL, 0, NULL, NULL,
                        NULL, NULL, NULL, NULL, $laid, $created, $created)";
            command.Parameters.AddWithValue("$egg", egg.EggId.ToString("D"));
            command.Parameters.AddWithValue("$farm", farmId);
            command.Parameters.AddWithValue("$clutch", clutchId.ToString("D"));
            command.Parameters.AddWithValue("$dam", egg.DamId.ToString());
            command.Parameters.AddWithValue("$species", egg.SpeciesCode);
            command.Parameters.AddWithValue("$laid", egg.LaidAt.TotalHours);
            command.Parameters.AddWithValue("$created", now);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        private static DateTimeOffset ParseTimestamp(string value) =>
            DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.None);

        private static string UtcNow() =>
            DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
    }
}
