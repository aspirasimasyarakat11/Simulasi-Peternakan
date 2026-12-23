using System;

namespace LivestockDynasty.Core
{
    /// <summary>A dated clinical or welfare observation. Codes are data, not diagnoses.</summary>
    public sealed class HealthObservation
    {
        public Guid ObservationId { get; }
        public AnimalId AnimalId { get; }
        public SimulationTime ObservedAt { get; }
        public string SignCode { get; }
        public int Severity { get; }
        public string Notes { get; }
        public string RecordedBy { get; }

        public HealthObservation(AnimalId animalId, SimulationTime observedAt,
            string signCode, int severity, string notes = null, string recordedBy = null)
            : this(Guid.NewGuid(), animalId, observedAt, signCode, severity, notes, recordedBy)
        {
        }

        /// <summary>
        /// Rehydrates an observation with its original immutable ID from persistence.
        /// This preserves provenance when domain assessments are rebuilt after reload.
        /// </summary>
        public HealthObservation(Guid observationId, AnimalId animalId, SimulationTime observedAt,
            string signCode, int severity, string notes = null, string recordedBy = null)
        {
            if (observationId == Guid.Empty)
                throw new ArgumentException("Observation ID cannot be empty.", nameof(observationId));
            if (string.IsNullOrWhiteSpace(signCode))
                throw new ArgumentException("Clinical sign code is required.", nameof(signCode));
            if (severity < 0 || severity > 5)
                throw new ArgumentOutOfRangeException(nameof(severity), "Severity must be between 0 and 5.");
            ObservationId = observationId;
            AnimalId = animalId;
            ObservedAt = observedAt;
            SignCode = signCode.Trim().ToLowerInvariant();
            Severity = severity;
            Notes = notes == null ? null : notes.Trim();
            RecordedBy = recordedBy == null ? null : recordedBy.Trim();
        }
    }
}
