using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Immutable persisted clinical sign observation; it is not a diagnosis.</summary>
    public sealed class PersistedHealthObservation
    {
        public Guid ObservationId { get; }
        public string FarmId { get; }
        public AnimalId AnimalId { get; }
        public SimulationTime ObservedAt { get; }
        public string SignCode { get; }
        public int Severity { get; }
        public string Notes { get; }
        public string RecordedBy { get; }

        public PersistedHealthObservation(Guid observationId, string farmId, AnimalId animalId,
            SimulationTime observedAt, string signCode, int severity, string notes, string recordedBy)
        {
            ObservationId = observationId;
            FarmId = farmId;
            AnimalId = animalId;
            ObservedAt = observedAt;
            SignCode = signCode;
            Severity = severity;
            Notes = notes;
            RecordedBy = recordedBy;
        }
    }
}
