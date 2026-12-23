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
