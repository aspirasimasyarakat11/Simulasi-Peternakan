using System;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// A recorded inspection, not an inferred developmental simulation.
    /// Stage codes must come from a reviewed species/breed reference protocol.
    /// </summary>
    public sealed class EmbryoDevelopmentObservation
    {
        public Guid ObservationId { get; }
        public Guid EggId { get; }
        public SimulationTime RecordedAt { get; }
        public int IncubationDay { get; }
        public string StageCode { get; }
        public bool? Viable { get; }
        public string Notes { get; }
        public string ObserverId { get; }

        public EmbryoDevelopmentObservation(Guid observationId, Guid eggId, SimulationTime recordedAt,
            int incubationDay, string stageCode, bool? viable, string notes, string observerId)
        {
            if (observationId == Guid.Empty) throw new ArgumentException("Observation ID cannot be empty.", nameof(observationId));
            if (eggId == Guid.Empty) throw new ArgumentException("Egg ID cannot be empty.", nameof(eggId));
            if (incubationDay < 1) throw new ArgumentOutOfRangeException(nameof(incubationDay));
            if (string.IsNullOrWhiteSpace(stageCode)) throw new ArgumentException("A reviewed stage code is required.", nameof(stageCode));
            if (string.IsNullOrWhiteSpace(observerId)) throw new ArgumentException("Observer ID is required.", nameof(observerId));
            ObservationId = observationId;
            EggId = eggId;
            RecordedAt = recordedAt;
            IncubationDay = incubationDay;
            StageCode = stageCode.Trim();
            Viable = viable;
            Notes = notes?.Trim();
            ObserverId = observerId.Trim();
        }
    }
}