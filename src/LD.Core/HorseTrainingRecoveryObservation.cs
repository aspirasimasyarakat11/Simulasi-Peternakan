using System;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Immutable, measured post-session recovery observation. Values are descriptive
    /// measurements only; this record does not diagnose fatigue, injury, or fitness.
    /// </summary>
    public sealed class HorseTrainingRecoveryObservationRecord
    {
        public Guid ObservationId { get; }
        public AnimalId HorseId { get; }
        public Guid TrainingRecordId { get; }
        public int MinutesAfterEnd { get; }
        public double? HeartRateBpm { get; }
        public double? RespirationRateBpm { get; }
        public string ProtocolCode { get; }
        public string EnvironmentNotes { get; }
        public string Notes { get; }

        public static HorseTrainingRecoveryObservationRecord Create(AnimalId horseId,
            Guid trainingRecordId, int minutesAfterEnd, double? heartRateBpm,
            double? respirationRateBpm, string protocolCode,
            string environmentNotes = null, string notes = null)
        {
            Validate(horseId, trainingRecordId, minutesAfterEnd, heartRateBpm,
                respirationRateBpm, protocolCode, environmentNotes, notes);
            return new HorseTrainingRecoveryObservationRecord(Guid.NewGuid(), horseId,
                trainingRecordId, minutesAfterEnd, heartRateBpm, respirationRateBpm,
                protocolCode.Trim(), Normalize(environmentNotes), Normalize(notes));
        }

        public static HorseTrainingRecoveryObservationRecord Rehydrate(Guid observationId,
            AnimalId horseId, Guid trainingRecordId, int minutesAfterEnd,
            double? heartRateBpm, double? respirationRateBpm, string protocolCode,
            string environmentNotes = null, string notes = null)
        {
            if (observationId == Guid.Empty)
                throw new ArgumentException("Recovery observation ID cannot be empty.", nameof(observationId));
            Validate(horseId, trainingRecordId, minutesAfterEnd, heartRateBpm,
                respirationRateBpm, protocolCode, environmentNotes, notes);
            return new HorseTrainingRecoveryObservationRecord(observationId, horseId,
                trainingRecordId, minutesAfterEnd, heartRateBpm, respirationRateBpm,
                protocolCode.Trim(), Normalize(environmentNotes), Normalize(notes));
        }

        private static void Validate(AnimalId horseId, Guid trainingRecordId,
            int minutesAfterEnd, double? heartRateBpm, double? respirationRateBpm,
            string protocolCode, string environmentNotes, string notes)
        {
            if (horseId.Value == Guid.Empty)
                throw new ArgumentException("Horse ID cannot be empty.", nameof(horseId));
            if (trainingRecordId == Guid.Empty)
                throw new ArgumentException("Training record ID cannot be empty.", nameof(trainingRecordId));
            if (minutesAfterEnd <= 0)
                throw new ArgumentOutOfRangeException(nameof(minutesAfterEnd));
            if (!heartRateBpm.HasValue && !respirationRateBpm.HasValue)
                throw new ArgumentException("At least one measured recovery value is required.");
            ValidatePositiveFinite(heartRateBpm, nameof(heartRateBpm));
            ValidatePositiveFinite(respirationRateBpm, nameof(respirationRateBpm));
            if (string.IsNullOrWhiteSpace(protocolCode) || protocolCode.Trim().Length > 80)
                throw new ArgumentException("A protocol code of 1–80 characters is required.", nameof(protocolCode));
            if (environmentNotes != null && environmentNotes.Length > 500)
                throw new ArgumentOutOfRangeException(nameof(environmentNotes));
            if (notes != null && notes.Length > 500)
                throw new ArgumentOutOfRangeException(nameof(notes));
        }

        private static void ValidatePositiveFinite(double? value, string parameterName)
        {
            if (value.HasValue && (double.IsNaN(value.Value) ||
                double.IsInfinity(value.Value) || value.Value <= 0))
                throw new ArgumentOutOfRangeException(parameterName);
        }

        private static string Normalize(string value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private HorseTrainingRecoveryObservationRecord(Guid observationId,
            AnimalId horseId, Guid trainingRecordId, int minutesAfterEnd,
            double? heartRateBpm, double? respirationRateBpm, string protocolCode,
            string environmentNotes, string notes)
        {
            ObservationId = observationId;
            HorseId = horseId;
            TrainingRecordId = trainingRecordId;
            MinutesAfterEnd = minutesAfterEnd;
            HeartRateBpm = heartRateBpm;
            RespirationRateBpm = respirationRateBpm;
            ProtocolCode = protocolCode;
            EnvironmentNotes = environmentNotes;
            Notes = notes;
        }
    }
}
