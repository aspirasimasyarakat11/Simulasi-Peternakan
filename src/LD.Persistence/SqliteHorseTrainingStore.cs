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
        public SimulationTime SimulationAt { get; }
        public string TaskCode { get; }
        public double StaffSkillLevel { get; }
        public double EfficiencyMultiplier { get; }
        public double BaseWorkUnitsPerHour { get; }
        public double WorkUnits { get; }
        public double HoursUsed { get; }

        internal PersistedHorseTrainingStaffWork(Guid assignmentId, Guid trainingRecordId,
            SimulationTime simulationAt, string taskCode, double staffSkillLevel,
            double efficiencyMultiplier, double baseWorkUnitsPerHour,
            double workUnits, double hoursUsed)
        {
            AssignmentId = assignmentId;
            TrainingRecordId = trainingRecordId;
            SimulationAt = simulationAt;
            TaskCode = taskCode;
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

        public Task AppendAsync(string farmId, HorseTrainingSessionRecord record,
            CancellationToken cancellationToken = default) =>
            AppendCoreAsync(farmId, record, null, null, cancellationToken);

        public Task AppendWithStaffAssignmentAsync(string farmId,
            HorseTrainingSessionRecord record, Guid staffAssignmentId,
            double staffBaseWorkUnitsPerHour, CancellationToken cancellationToken = default) =>
            AppendCoreAsync(farmId, record, staffAssignmentId,
                staffBaseWorkUnitsPerHour, cancellationToken);

        private async Task AppendCoreAsync(string farmId, HorseTrainingSessionRecord record,
            Guid? staffAssignmentId, double? staffBaseWorkUnitsPerHour,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (record == null) throw new ArgumentNullException(nameof(record));
            if (staffAssignmentId.HasValue != staffBaseWorkUnitsPerHour.HasValue)
                throw new ArgumentException("Staff assignment and base work rate must be supplied together.");
            if (staffAssignmentId == Guid.Empty)
                throw new ArgumentException("Staff assignment ID cannot be empty.", nameof(staffAssignmentId));
            if (staffBaseWorkUnitsPerHour.HasValue &&
                (double.IsNaN(staffBaseWorkUnitsPerHour.Value) ||
                 double.IsInfinity(staffBaseWorkUnitsPerHour.Value) ||
                 staffBaseWorkUnitsPerHour.Value <= 0))
                throw new ArgumentOutOfRangeException(nameof(staffBaseWorkUnitsPerHour));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            double? workUnits = null;
            double? hoursUsed = null;
            double? staffSkillLevel = null;
            double? efficiencyMultiplier = null;
            if (staffAssignmentId.HasValue)
            {
                if (!record.TrainerStaffId.HasValue)
                    throw new InvalidOperationException("A staff-assigned training session must identify its trainer.");

                await using var assignmentCommand = connection.CreateCommand();
                assignmentCommand.Transaction = (SqliteTransaction)transaction;
                assignmentCommand.CommandText = @"SELECT a.staff_id, a.assigned_hour, a.ended_hour,
                    a.task_code, a.species_code, a.farm_id, a.building_instance_id
                    FROM farm_staff_assignments a WHERE a.assignment_id = $assignment";
                assignmentCommand.Parameters.AddWithValue("$assignment", staffAssignmentId.Value.ToString("D"));

                string assignedStaffId;
                long assignedHour;
                long? assignmentEndedHour;
                string taskCode;
                string speciesCode;
                string assignedFarmId;
                string buildingInstanceId;
                await using (var reader = await assignmentCommand.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        throw new InvalidOperationException("Horse-training staff assignment was not found.");
                    assignedStaffId = reader.GetString(0);
                    assignedHour = reader.GetInt64(1);
                    assignmentEndedHour = reader.IsDBNull(2) ? (long?)null : reader.GetInt64(2);
                    taskCode = reader.GetString(3);
                    speciesCode = reader.IsDBNull(4) ? null : reader.GetString(4);
                    assignedFarmId = reader.GetString(5);
                    buildingInstanceId = reader.IsDBNull(6) ? null : reader.GetString(6);
                }

                if (!Guid.TryParse(assignedStaffId, out var parsedStaffId) ||
                    parsedStaffId != record.TrainerStaffId.Value ||
                    !string.Equals(assignedFarmId, farmId.Trim(), StringComparison.Ordinal) ||
                    !string.Equals(taskCode, "horse_training", StringComparison.Ordinal) ||
                    (speciesCode != null && !string.Equals(speciesCode, "horse", StringComparison.Ordinal)) ||
                    buildingInstanceId != null)
                    throw new InvalidOperationException("The selected assignment is not a matching unscoped horse-training assignment.");
                if (assignedHour > record.StartedAt.TotalHours ||
                    (assignmentEndedHour.HasValue && assignmentEndedHour.Value < record.EndedAt.TotalHours))
                    throw new InvalidOperationException("The training session must fit inside the staff assignment period.");

                await using var skillCommand = connection.CreateCommand();
                skillCommand.Transaction = (SqliteTransaction)transaction;
                skillCommand.CommandText = @"SELECT skill_level, is_active FROM farm_staff_history
                    WHERE staff_id = $staff AND simulation_hour <= $endHour
                    ORDER BY simulation_hour DESC LIMIT 1";
                skillCommand.Parameters.AddWithValue("$staff", assignedStaffId);
                skillCommand.Parameters.AddWithValue("$endHour", record.EndedAt.TotalHours);
                await using (var reader = await skillCommand.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false) || reader.GetInt32(1) != 1)
                        throw new InvalidOperationException("The trainer must be active at the training session time.");
                    staffSkillLevel = reader.GetDouble(0);
                }

                hoursUsed = record.DurationMinutes / 60d;
                var availableHours = record.EndedAt.TotalHours - assignedHour;
                await using var usedHoursCommand = connection.CreateCommand();
                usedHoursCommand.Transaction = (SqliteTransaction)transaction;
                usedHoursCommand.CommandText = @"SELECT COALESCE(SUM(hours_used), 0)
                    FROM farm_staff_horse_training_work WHERE assignment_id = $assignment AND simulation_hour <= $currentHour";
                usedHoursCommand.Parameters.AddWithValue("$assignment", staffAssignmentId.Value.ToString("D"));
                usedHoursCommand.Parameters.AddWithValue("$currentHour", record.EndedAt.TotalHours);
                var alreadyUsed = Convert.ToDouble(
                    await usedHoursCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
                if (alreadyUsed + hoursUsed.Value > availableHours + 0.0000001d)
                    throw new InvalidOperationException("Horse-training work exceeds the assignment's elapsed-hour capacity.");

                await using var overlapCommand = connection.CreateCommand();
                overlapCommand.Transaction = (SqliteTransaction)transaction;
                overlapCommand.CommandText = @"SELECT COUNT(*)
                    FROM farm_staff_horse_training_work w
                    JOIN horse_training_sessions existing ON existing.record_id = w.training_record_id
                    WHERE w.assignment_id = $assignment
                      AND existing.started_hour < $endHour
                      AND existing.ended_hour > $startHour";
                overlapCommand.Parameters.AddWithValue("$assignment", staffAssignmentId.Value.ToString("D"));
                overlapCommand.Parameters.AddWithValue("$startHour", record.StartedAt.TotalHours);
                overlapCommand.Parameters.AddWithValue("$endHour", record.EndedAt.TotalHours);
                var overlappingSessions = Convert.ToInt32(
                    await overlapCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
                if (overlappingSessions > 0)
                    throw new InvalidOperationException("A trainer cannot be assigned to overlapping horse-training sessions.");

                efficiencyMultiplier = StaffWorkEstimate.EfficiencyFromSkill(staffSkillLevel.Value);
                workUnits = hoursUsed.Value * staffBaseWorkUnitsPerHour.Value * efficiencyMultiplier.Value;
                if (double.IsNaN(workUnits.Value) || double.IsInfinity(workUnits.Value) || workUnits.Value <= 0)
                    throw new InvalidOperationException("Calculated horse-training work units are invalid.");
            }

            await using var command = connection.CreateCommand();
            command.Transaction = (SqliteTransaction)transaction;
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

            if (staffAssignmentId.HasValue)
            {
                await using var workCommand = connection.CreateCommand();
                workCommand.Transaction = (SqliteTransaction)transaction;
                workCommand.CommandText = @"INSERT INTO farm_staff_horse_training_work
                    (assignment_id, training_record_id, simulation_hour, task_code, staff_skill_level,
                     efficiency_multiplier, base_work_units_per_hour, work_units, hours_used)
                    VALUES ($assignment, $record, $hour, 'horse_training', $staffSkill,
                            $efficiency, $baseRate, $workUnits, $hoursUsed)";
                workCommand.Parameters.AddWithValue("$assignment", staffAssignmentId.Value.ToString("D"));
                workCommand.Parameters.AddWithValue("$record", record.RecordId.ToString("D"));
                workCommand.Parameters.AddWithValue("$hour", record.EndedAt.TotalHours);
                workCommand.Parameters.AddWithValue("$staffSkill", staffSkillLevel.Value);
                workCommand.Parameters.AddWithValue("$efficiency", efficiencyMultiplier.Value);
                workCommand.Parameters.AddWithValue("$baseRate", staffBaseWorkUnitsPerHour.Value);
                workCommand.Parameters.AddWithValue("$workUnits", workUnits.Value);
                workCommand.Parameters.AddWithValue("$hoursUsed", hoursUsed.Value);
                await workCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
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

        public async Task<IReadOnlyList<PersistedHorseTrainingStaffWork>> ReadStaffWorkByAssignmentAsync(
            Guid assignmentId, CancellationToken cancellationToken = default)
        {
            var results = new List<PersistedHorseTrainingStaffWork>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT assignment_id, training_record_id, simulation_hour,
                task_code, staff_skill_level, efficiency_multiplier, base_work_units_per_hour,
                work_units, hours_used
                FROM farm_staff_horse_training_work WHERE assignment_id = $assignment
                ORDER BY simulation_hour, training_record_id";
            command.Parameters.AddWithValue("$assignment", assignmentId.ToString("D"));
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                results.Add(new PersistedHorseTrainingStaffWork(
                    Guid.Parse(reader.GetString(0)), Guid.Parse(reader.GetString(1)),
                    new SimulationTime(reader.GetInt64(2)), reader.GetString(3),
                    reader.GetDouble(4), reader.GetDouble(5), reader.GetDouble(6),
                    reader.GetDouble(7), reader.GetDouble(8)));
            }
            return results.AsReadOnly();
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
