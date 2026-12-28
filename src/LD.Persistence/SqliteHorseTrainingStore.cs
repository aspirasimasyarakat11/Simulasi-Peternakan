using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    public sealed class PersistedHorseTrainingSessionRecord
    {
        public Guid RecordId { get; }
        public string FarmId { get; }
        public AnimalId HorseId { get; }
        public SimulationTime StartedAt { get; }
        public SimulationTime EndedAt { get; }
        public HorseTrainingDiscipline Discipline { get; }
        public HorseTrainingIntensity Intensity { get; }
        public double DurationMinutes { get; }
        public double? DistanceKm { get; }
        public double? AverageHeartRateBpm { get; }
        public Guid? TrainerStaffId { get; }
        public string Notes { get; }

        internal PersistedHorseTrainingSessionRecord(Guid recordId, string farmId,
            AnimalId horseId, SimulationTime startedAt, SimulationTime endedAt,
            HorseTrainingDiscipline discipline, HorseTrainingIntensity intensity,
            double durationMinutes, double? distanceKm, double? averageHeartRateBpm,
            Guid? trainerStaffId, string notes)
        {
            RecordId = recordId;
            FarmId = farmId;
            HorseId = horseId;
            StartedAt = startedAt;
            EndedAt = endedAt;
            Discipline = discipline;
            Intensity = intensity;
            DurationMinutes = durationMinutes;
            DistanceKm = distanceKm;
            AverageHeartRateBpm = averageHeartRateBpm;
            TrainerStaffId = trainerStaffId;
            Notes = notes;
        }
    }


    public sealed class PersistedHorseTrainingStaffWork
    {
        public Guid AssignmentId { get; }
        public Guid TrainingRecordId { get; }
        public long SimulationHour { get; }
        public double? StaffSkillLevel { get; }
        public double? EfficiencyMultiplier { get; }
        public double? BaseWorkUnitsPerHour { get; }
        public double WorkUnits { get; }
        public double HoursUsed { get; }

        internal PersistedHorseTrainingStaffWork(Guid assignmentId, Guid trainingRecordId,
            long simulationHour, double? staffSkillLevel, double? efficiencyMultiplier,
            double? baseWorkUnitsPerHour, double workUnits, double hoursUsed)
        {
            AssignmentId = assignmentId;
            TrainingRecordId = trainingRecordId;
            SimulationHour = simulationHour;
            StaffSkillLevel = staffSkillLevel;
            EfficiencyMultiplier = efficiencyMultiplier;
            BaseWorkUnitsPerHour = baseWorkUnitsPerHour;
            WorkUnits = workUnits;
            HoursUsed = hoursUsed;
        }
    }

    /// <summary>SQLite append-only persistence for measured horse training sessions.</summary>
    public sealed class SqliteHorseTrainingStore
    {
        private readonly SqliteDatabase _database;

        public SqliteHorseTrainingStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task AppendAsync(string farmId, HorseTrainingSessionRecord record,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (record == null) throw new ArgumentNullException(nameof(record));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO horse_training_sessions
                (record_id, farm_id, horse_id, started_hour, ended_hour, discipline,
                 intensity, duration_minutes, distance_km, average_heart_rate_bpm,
                 trainer_staff_id, notes, recorded_at_utc)
                VALUES ($record, $farm, $horse, $start, $end, $discipline,
                        $intensity, $duration, $distance, $heartRate, $trainer, $notes, $created)";
            command.Parameters.AddWithValue("$record", record.RecordId.ToString("D"));
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$horse", record.HorseId.ToString());
            command.Parameters.AddWithValue("$start", record.StartedAt.TotalHours);
            command.Parameters.AddWithValue("$end", record.EndedAt.TotalHours);
            command.Parameters.AddWithValue("$discipline", (int)record.Discipline);
            command.Parameters.AddWithValue("$intensity", (int)record.Intensity);
            command.Parameters.AddWithValue("$duration", record.DurationMinutes);
            command.Parameters.AddWithValue("$distance", (object)record.DistanceKm ?? DBNull.Value);
            command.Parameters.AddWithValue("$heartRate", (object)record.AverageHeartRateBpm ?? DBNull.Value);
            command.Parameters.AddWithValue("$trainer", record.TrainerStaffId.HasValue
                ? (object)record.TrainerStaffId.Value.ToString("D") : DBNull.Value);
            command.Parameters.AddWithValue("$notes", (object)record.Notes ?? DBNull.Value);
            command.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }


        /// <summary>
        /// Atomically stores a training session and the trainer's measured work against a
        /// matching horse-training assignment. Work hours are the recorded session duration.
        /// </summary>
        public async Task AppendWithStaffWorkAsync(string farmId, HorseTrainingSessionRecord record,
            Guid staffAssignmentId, double staffBaseWorkUnitsPerHour,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (record == null) throw new ArgumentNullException(nameof(record));
            if (!record.TrainerStaffId.HasValue)
                throw new ArgumentException("A staff-linked training session must identify its trainer.", nameof(record));
            if (staffAssignmentId == Guid.Empty)
                throw new ArgumentException("Staff assignment ID cannot be empty.", nameof(staffAssignmentId));
            if (double.IsNaN(staffBaseWorkUnitsPerHour) ||
                double.IsInfinity(staffBaseWorkUnitsPerHour) || staffBaseWorkUnitsPerHour <= 0)
                throw new ArgumentOutOfRangeException(nameof(staffBaseWorkUnitsPerHour));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            Guid assignedStaffId;
            long assignedHour;
            long? endedHour;
            string taskCode;
            string speciesCode;
            string assignedFarmId;
            string buildingInstanceId;
            await using (var assignmentCheck = connection.CreateCommand())
            {
                assignmentCheck.Transaction = (SqliteTransaction)transaction;
                assignmentCheck.CommandText = @"SELECT a.staff_id, a.assigned_hour, a.ended_hour,
                    a.task_code, a.species_code, a.farm_id, a.building_instance_id
                    FROM farm_staff_assignments a WHERE a.assignment_id = $assignment";
                assignmentCheck.Parameters.AddWithValue("$assignment", staffAssignmentId.ToString("D"));
                await using var reader = await assignmentCheck.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    throw new InvalidOperationException("Horse training staff assignment was not found.");
                assignedStaffId = Guid.Parse(reader.GetString(0));
                assignedHour = reader.GetInt64(1);
                endedHour = reader.IsDBNull(2) ? (long?)null : reader.GetInt64(2);
                taskCode = reader.GetString(3);
                speciesCode = reader.IsDBNull(4) ? null : reader.GetString(4);
                assignedFarmId = reader.GetString(5);
                buildingInstanceId = reader.IsDBNull(6) ? null : reader.GetString(6);
            }

            if (assignedStaffId != record.TrainerStaffId.Value ||
                !string.Equals(assignedFarmId, farmId.Trim(), StringComparison.Ordinal) ||
                !string.Equals(taskCode, "horse_training", StringComparison.Ordinal) ||
                (speciesCode != null && !string.Equals(speciesCode, "horse", StringComparison.Ordinal)) ||
                buildingInstanceId != null)
                throw new InvalidOperationException("The selected assignment is not an unscoped horse-training assignment for this trainer and farm.");
            if (assignedHour > record.StartedAt.TotalHours ||
                (endedHour.HasValue && endedHour.Value < record.EndedAt.TotalHours))
                throw new InvalidOperationException("The training session must fit inside the staff assignment period.");

            double skillLevel;
            await using (var skillCheck = connection.CreateCommand())
            {
                skillCheck.Transaction = (SqliteTransaction)transaction;
                skillCheck.CommandText = @"SELECT skill_level, is_active
                    FROM farm_staff_history
                    WHERE staff_id = $staff AND simulation_hour <= $endHour
                    ORDER BY simulation_hour DESC LIMIT 1";
                skillCheck.Parameters.AddWithValue("$staff", assignedStaffId.ToString("D"));
                skillCheck.Parameters.AddWithValue("$endHour", record.EndedAt.TotalHours);
                await using var reader = await skillCheck.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false) || reader.GetInt32(1) != 1)
                    throw new InvalidOperationException("The assigned trainer must be active at the training session time.");
                skillLevel = Convert.ToDouble(reader.GetValue(0), System.Globalization.CultureInfo.InvariantCulture);
                if (double.IsNaN(skillLevel) || double.IsInfinity(skillLevel) || skillLevel < 0 || skillLevel > 100)
                    throw new InvalidOperationException("Historical trainer skill is outside the supported range.");
            }

            var efficiencyMultiplier = StaffWorkEstimate.EfficiencyFromSkill(skillLevel);
            var sessionHours = record.DurationMinutes / 60d;
            var workUnits = sessionHours * staffBaseWorkUnitsPerHour * efficiencyMultiplier;
            if (double.IsNaN(workUnits) || double.IsInfinity(workUnits) || workUnits <= 0)
                throw new InvalidOperationException("Calculated horse-training work units are invalid.");

            await using (var capacityCheck = connection.CreateCommand())
            {
                capacityCheck.Transaction = (SqliteTransaction)transaction;
                capacityCheck.CommandText = @"SELECT COALESCE(SUM(hours_used), 0)
                    FROM horse_training_staff_work
                    WHERE assignment_id = $assignment AND simulation_hour <= $endHour";
                capacityCheck.Parameters.AddWithValue("$assignment", staffAssignmentId.ToString("D"));
                capacityCheck.Parameters.AddWithValue("$endHour", record.EndedAt.TotalHours);
                var used = Convert.ToDouble(await capacityCheck.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false),
                    System.Globalization.CultureInfo.InvariantCulture);
                var elapsed = record.EndedAt.TotalHours - assignedHour;
                if (used + sessionHours > elapsed + 0.0000001)
                    throw new InvalidOperationException("The staff assignment does not have enough elapsed capacity for this training session.");
            }

            await using (var overlapCheck = connection.CreateCommand())
            {
                overlapCheck.Transaction = (SqliteTransaction)transaction;
                overlapCheck.CommandText = @"SELECT COUNT(*)
                    FROM horse_training_staff_work w
                    INNER JOIN horse_training_sessions h ON h.record_id = w.training_record_id
                    WHERE w.assignment_id = $assignment
                      AND h.started_hour < $endHour
                      AND h.ended_hour > $startHour";
                overlapCheck.Parameters.AddWithValue("$assignment", staffAssignmentId.ToString("D"));
                overlapCheck.Parameters.AddWithValue("$startHour", record.StartedAt.TotalHours);
                overlapCheck.Parameters.AddWithValue("$endHour", record.EndedAt.TotalHours);
                var overlaps = Convert.ToInt32(await overlapCheck.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
                if (overlaps > 0)
                    throw new InvalidOperationException("One trainer cannot conduct overlapping horse-training sessions.");
            }

            await using (var insert = connection.CreateCommand())
            {
                insert.Transaction = (SqliteTransaction)transaction;
                insert.CommandText = @"INSERT INTO horse_training_sessions
                    (record_id, farm_id, horse_id, started_hour, ended_hour, discipline,
                     intensity, duration_minutes, distance_km, average_heart_rate_bpm,
                     trainer_staff_id, notes, recorded_at_utc)
                    VALUES ($record, $farm, $horse, $start, $end, $discipline,
                        $intensity, $duration, $distance, $heartRate, $trainer, $notes, $created)";
                insert.Parameters.AddWithValue("$record", record.RecordId.ToString("D"));
                insert.Parameters.AddWithValue("$farm", farmId.Trim());
                insert.Parameters.AddWithValue("$horse", record.HorseId.ToString());
                insert.Parameters.AddWithValue("$start", record.StartedAt.TotalHours);
                insert.Parameters.AddWithValue("$end", record.EndedAt.TotalHours);
                insert.Parameters.AddWithValue("$discipline", (int)record.Discipline);
                insert.Parameters.AddWithValue("$intensity", (int)record.Intensity);
                insert.Parameters.AddWithValue("$duration", record.DurationMinutes);
                insert.Parameters.AddWithValue("$distance", (object)record.DistanceKm ?? DBNull.Value);
                insert.Parameters.AddWithValue("$heartRate", (object)record.AverageHeartRateBpm ?? DBNull.Value);
                insert.Parameters.AddWithValue("$trainer", record.TrainerStaffId.Value.ToString("D"));
                insert.Parameters.AddWithValue("$notes", (object)record.Notes ?? DBNull.Value);
                insert.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await using (var work = connection.CreateCommand())
            {
                work.Transaction = (SqliteTransaction)transaction;
                work.CommandText = @"INSERT INTO horse_training_staff_work
                    (assignment_id, training_record_id, simulation_hour, task_code,
                     staff_skill_level, efficiency_multiplier, base_work_units_per_hour,
                     work_units, hours_used)
                    VALUES ($assignment, $record, $hour, 'horse_training',
                            $skill, $efficiency, $baseRate, $units, $hours)";
                work.Parameters.AddWithValue("$assignment", staffAssignmentId.ToString("D"));
                work.Parameters.AddWithValue("$record", record.RecordId.ToString("D"));
                work.Parameters.AddWithValue("$hour", record.EndedAt.TotalHours);
                work.Parameters.AddWithValue("$skill", skillLevel);
                work.Parameters.AddWithValue("$efficiency", efficiencyMultiplier);
                work.Parameters.AddWithValue("$baseRate", staffBaseWorkUnitsPerHour);
                work.Parameters.AddWithValue("$units", workUnits);
                work.Parameters.AddWithValue("$hours", sessionHours);
                await work.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<PersistedHorseTrainingStaffWork>> ReadStaffWorkByAssignmentAsync(
            Guid assignmentId, CancellationToken cancellationToken = default)
        {
            var results = new List<PersistedHorseTrainingStaffWork>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT assignment_id, training_record_id, simulation_hour,
                staff_skill_level, efficiency_multiplier, base_work_units_per_hour, work_units, hours_used
                FROM horse_training_staff_work WHERE assignment_id = $assignment
                ORDER BY simulation_hour, training_record_id";
            command.Parameters.AddWithValue("$assignment", assignmentId.ToString("D"));
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                results.Add(new PersistedHorseTrainingStaffWork(Guid.Parse(reader.GetString(0)),
                    Guid.Parse(reader.GetString(1)), reader.GetInt64(2),
                    reader.IsDBNull(3) ? (double?)null : reader.GetDouble(3),
                    reader.IsDBNull(4) ? (double?)null : reader.GetDouble(4),
                    reader.IsDBNull(5) ? (double?)null : reader.GetDouble(5),
                    reader.GetDouble(6), reader.GetDouble(7)));
            return results.AsReadOnly();
        }

        public async Task<IReadOnlyList<PersistedHorseTrainingSessionRecord>> ReadByHorseAsync(
            AnimalId horseId, CancellationToken cancellationToken = default)
        {
            var results = new List<PersistedHorseTrainingSessionRecord>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT record_id, farm_id, horse_id, started_hour, ended_hour,
                discipline, intensity, duration_minutes, distance_km, average_heart_rate_bpm,
                trainer_staff_id, notes
                FROM horse_training_sessions WHERE horse_id = $horse
                ORDER BY started_hour, record_id";
            command.Parameters.AddWithValue("$horse", horseId.ToString());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                results.Add(ReadRecord(reader));
            return results.AsReadOnly();
        }

        /// <summary>Reads training sessions attributed to one farm at session time.</summary>
        public async Task<IReadOnlyList<PersistedHorseTrainingSessionRecord>> ReadByHorseAndFarmAsync(
            AnimalId horseId, string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var results = new List<PersistedHorseTrainingSessionRecord>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT record_id, farm_id, horse_id, started_hour, ended_hour,
                discipline, intensity, duration_minutes, distance_km, average_heart_rate_bpm,
                trainer_staff_id, notes
                FROM horse_training_sessions WHERE horse_id = $horse AND farm_id = $farm
                ORDER BY started_hour, record_id";
            command.Parameters.AddWithValue("$horse", horseId.ToString());
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                results.Add(ReadRecord(reader));
            return results.AsReadOnly();
        }

        public async Task<HorseTrainingLedger> LoadLedgerAsync(AnimalId horseId,
            CancellationToken cancellationToken = default)
        {
            var persisted = await ReadByHorseAsync(horseId, cancellationToken).ConfigureAwait(false);
            var ledger = new HorseTrainingLedger(horseId);
            foreach (var item in persisted)
            {
                ledger.Append(HorseTrainingSessionRecord.Rehydrate(item.RecordId, item.HorseId,
                    item.StartedAt, item.EndedAt, item.Discipline, item.Intensity,
                    item.DistanceKm, item.AverageHeartRateBpm, item.TrainerStaffId, item.Notes));
            }
            return ledger;
        }

        /// <summary>Loads a horse's training ledger limited to sessions recorded by one farm.</summary>
        public async Task<HorseTrainingLedger> LoadLedgerByHorseAndFarmAsync(
            AnimalId horseId, string farmId, CancellationToken cancellationToken = default)
        {
            var persisted = await ReadByHorseAndFarmAsync(horseId, farmId, cancellationToken)
                .ConfigureAwait(false);
            var ledger = new HorseTrainingLedger(horseId);
            foreach (var item in persisted)
            {
                ledger.Append(HorseTrainingSessionRecord.Rehydrate(item.RecordId, item.HorseId,
                    item.StartedAt, item.EndedAt, item.Discipline, item.Intensity,
                    item.DistanceKm, item.AverageHeartRateBpm, item.TrainerStaffId, item.Notes));
            }
            return ledger;
        }

        public async Task<IReadOnlyList<PersistedHorseTrainingSessionRecord>> ReadByFarmAsync(
            string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var results = new List<PersistedHorseTrainingSessionRecord>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT record_id, farm_id, horse_id, started_hour, ended_hour,
                discipline, intensity, duration_minutes, distance_km, average_heart_rate_bpm,
                trainer_staff_id, notes
                FROM horse_training_sessions WHERE farm_id = $farm
                ORDER BY started_hour, horse_id, record_id";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                results.Add(ReadRecord(reader));
            return results.AsReadOnly();
        }

        private static PersistedHorseTrainingSessionRecord ReadRecord(SqliteDataReader reader)
        {
            var disciplineValue = reader.GetInt32(5);
            var intensityValue = reader.GetInt32(6);
            if (!Enum.IsDefined(typeof(HorseTrainingDiscipline), disciplineValue) ||
                !Enum.IsDefined(typeof(HorseTrainingIntensity), intensityValue))
                throw new InvalidOperationException("Persisted horse training enum value is invalid.");

            return new PersistedHorseTrainingSessionRecord(
                Guid.Parse(reader.GetString(0)),
                reader.GetString(1),
                new AnimalId(Guid.Parse(reader.GetString(2))),
                new SimulationTime(reader.GetInt64(3)),
                new SimulationTime(reader.GetInt64(4)),
                (HorseTrainingDiscipline)disciplineValue,
                (HorseTrainingIntensity)intensityValue,
                reader.GetDouble(7),
                reader.IsDBNull(8) ? (double?)null : reader.GetDouble(8),
                reader.IsDBNull(9) ? (double?)null : reader.GetDouble(9),
                reader.IsDBNull(10) ? (Guid?)null : Guid.Parse(reader.GetString(10)),
                reader.IsDBNull(11) ? null : reader.GetString(11));
        }
    }
}
