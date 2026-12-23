using System;

namespace LivestockDynasty.Core
{
    /// <summary>Immutable audit entry for one scheduled avian laying opportunity.</summary>
    public sealed class AvianLayingAttempt
    {
        public SimulationTime ScheduledAt { get; }
        public long IntervalHours { get; }
        public bool EggLaid { get; }
        public Guid? EggId { get; }

        public AvianLayingAttempt(SimulationTime scheduledAt, long intervalHours,
            bool eggLaid, Guid? eggId)
        {
            if (intervalHours < 1) throw new ArgumentOutOfRangeException(nameof(intervalHours));
            if (eggLaid != eggId.HasValue)
                throw new ArgumentException("A laid attempt must reference exactly one egg; a skipped attempt must not.");
            if (eggId == Guid.Empty) throw new ArgumentException("Egg ID cannot be empty.", nameof(eggId));
            ScheduledAt = scheduledAt;
            IntervalHours = intervalHours;
            EggLaid = eggLaid;
            EggId = eggId;
        }
    }
}
