using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    public sealed class PersistedHorseTrainingRecoveryObservation
    {
        public Guid ObservationId { get; }
        public string FarmId { get; }
        public AnimalId HorseId { get; }
        public Guid TrainingRecordId { get; }
        public SimulationTime SessionStartedAt { get; }
        public SimulationTime SessionEndedAt { get; }
        public int MinutesAfterEnd { get; }
        public double? HeartRateBpm { get; }
        public double? RespirationRateBpm { get; }
        public string ProtocolCode { get; }
        public string EnvironmentNotes { get; }
        public string Notes { get; }
        public DateTimeOffset RecordedAtUtc { get; }

        internal PersistedHorseTrainingRecoveryObservation(Guid observationId,
            string farmId, AnimalId horseId, Guid trainingRecordId,
            SimulationTime sessionStartedAt, SimulationTime sessionEndedAt,
            int minutesAfterEnd, double? heartRateBpm, double? respirationRateBpm,
            string protocolCode, string environmentNotes, string notes,
            DateTimeOffset recordedAtUtc)
        {
            ObservationId = observationId;
            FarmId = farmId;
            HorseId = horseId;
            TrainingRecordId = trainingRecordId;
            SessionStartedAt = sessionStartedAt;
            SessionEndedAt = sessionEndedAt;
            MinutesAfterEnd = minutesAfterEnd;
            HeartRateBpm = heartRateBpm;
            RespirationRateBpm = respirationRateBpm;
            ProtocolCode = protocolCode;
            EnvironmentNotes = environmentNotes;
            Notes = notes;
            RecordedAtUtc = recordedAtUtc;
        }
    }

    /// <summary>SQLite append-only persistence for measured post-session recovery observations.</summary>
    public sealed class SqliteHorseTrainingRecoveryStore
    {
        private readonly SqliteDatabase _database;

        public SqliteHorseTrainingRecoveryStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task AppendAsync(string farmId,
            HorseTrainingRecoveryObservationRecord observation,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (observation == null) throw new ArgumentNullException(nameof(observation));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO horse_training_recovery_observations
                (observation_id, farm_id, horse_id, training_record_id, minutes_after_end,
                 heart_rate_bpm, respiration_rate_bpm, protocol_code, environment_notes,
                 notes, recorded_at_utc)
                VALUES ($id, $farm, $horse, $training, $minutes, $heartRate, $respiration,
                        $protocol, $environment, $notes, $recorded)";
            command.Parameters.AddWithValue("$id", observation.ObservationId.ToString("D"));
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$horse", observation.HorseId.ToString());
            command.Parameters.AddWithValue("$training", observation.TrainingRecordId.ToString("D"));
            command.Parameters.AddWithValue("$minutes", observation.MinutesAfterEnd);
            command.Parameters.AddWithValue("$heartRate", (object)observation.HeartRateBpm ?? DBNull.Value);
            command.Parameters.AddWithValue("$respiration", (object)observation.RespirationRateBpm ?? DBNull.Value);
            command.Parameters.AddWithValue("$protocol", observation.ProtocolCode);
            command.Parameters.AddWithValue("$environment", (object)observation.EnvironmentNotes ?? DBNull.Value);
            command.Parameters.AddWithValue("$notes", (object)observation.Notes ?? DBNull.Value);
            command.Parameters.AddWithValue("$recorded", DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<PersistedHorseTrainingRecoveryObservation>> ReadByHorseAsync(
            AnimalId horseId, CancellationToken cancellationToken = default) =>
            ReadAsync("o.horse_id = $horse", horseId.ToString(), null, null, cancellationToken);

        public Task<IReadOnlyList<PersistedHorseTrainingRecoveryObservation>> ReadByTrainingSessionAsync(
            Guid trainingRecordId, CancellationToken cancellationToken = default)
        {
            if (trainingRecordId == Guid.Empty)
                throw new ArgumentException("Training record ID cannot be empty.", nameof(trainingRecordId));
            return ReadAsync("o.training_record_id = $training", null,
                trainingRecordId.ToString("D"), null, cancellationToken);
        }

        /// <summary>Reads recovery observations attributed to one farm at session time.</summary>
        public Task<IReadOnlyList<PersistedHorseTrainingRecoveryObservation>> ReadByHorseAndFarmAsync(
            AnimalId horseId, string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            return ReadAsync("o.horse_id = $horse AND o.farm_id = $farm",
                horseId.ToString(), null, farmId.Trim(), cancellationToken);
        }

        /// <summary>Reads a session's recovery observations only within its recorded farm.</summary>
        public Task<IReadOnlyList<PersistedHorseTrainingRecoveryObservation>> ReadByTrainingSessionAndFarmAsync(
            Guid trainingRecordId, string farmId, CancellationToken cancellationToken = default)
        {
            if (trainingRecordId == Guid.Empty)
                throw new ArgumentException("Training record ID cannot be empty.", nameof(trainingRecordId));
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            return ReadAsync("o.training_record_id = $training AND o.farm_id = $farm",
                null, trainingRecordId.ToString("D"), farmId.Trim(), cancellationToken);
        }

        private async Task<IReadOnlyList<PersistedHorseTrainingRecoveryObservation>> ReadAsync(
            string whereClause, string horseId, string trainingRecordId, string farmId,
            CancellationToken cancellationToken)
        {
            var results = new List<PersistedHorseTrainingRecoveryObservation>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT o.observation_id, o.farm_id, o.horse_id,
                o.training_record_id, s.started_hour, s.ended_hour, o.minutes_after_end,
                o.heart_rate_bpm, o.respiration_rate_bpm, o.protocol_code,
                o.environment_notes, o.notes, o.recorded_at_utc
                FROM horse_training_recovery_observations o
                INNER JOIN horse_training_sessions s ON s.record_id = o.training_record_id
                WHERE " + whereClause + @"
                ORDER BY s.ended_hour DESC, o.minutes_after_end, o.recorded_at_utc";
            if (horseId != null) command.Parameters.AddWithValue("$horse", horseId);
            if (trainingRecordId != null) command.Parameters.AddWithValue("$training", trainingRecordId);
            if (farmId != null) command.Parameters.AddWithValue("$farm", farmId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                results.Add(new PersistedHorseTrainingRecoveryObservation(
                    Guid.Parse(reader.GetString(0)), reader.GetString(1),
                    new AnimalId(Guid.Parse(reader.GetString(2))), Guid.Parse(reader.GetString(3)),
                    new SimulationTime(reader.GetInt64(4)), new SimulationTime(reader.GetInt64(5)),
                    reader.GetInt32(6),
                    reader.IsDBNull(7) ? (double?)null : reader.GetDouble(7),
                    reader.IsDBNull(8) ? (double?)null : reader.GetDouble(8),
                    reader.GetString(9), reader.IsDBNull(10) ? null : reader.GetString(10),
                    reader.IsDBNull(11) ? null : reader.GetString(11),
                    DateTimeOffset.Parse(reader.GetString(12), CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind)));
            }
            return results.AsReadOnly();
        }
    }
}
