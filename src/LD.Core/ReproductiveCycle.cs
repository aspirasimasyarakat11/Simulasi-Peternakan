using System;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Mammalian gestation aggregate. Avian egg incubation is tracked per egg by AvianEgg;
    /// this type must not be used as a substitute for individual egg lifecycle records.
    /// </summary>
    public sealed class ReproductiveCycle
    {
        public Guid CycleId { get; }
        public AnimalId DamId { get; }
        public string SpeciesCode { get; }
        public ReproductiveCycleType CycleType { get; }
        public ReproductiveCycleStatus Status { get; private set; }
        public SimulationTime StartedAt { get; }
        public SimulationTime DueAt { get; }
        public int ExpectedOffspringMinimum { get; }
        public int ExpectedOffspringMaximum { get; }
        public AnimalId? SireId { get; }
        public string OutcomeReason { get; private set; }

        public ReproductiveCycle(Guid cycleId, AnimalId damId, string speciesCode,
            ReproductiveCycleType cycleType, SimulationTime startedAt, long durationHours,
            int expectedOffspringMinimum, int expectedOffspringMaximum, AnimalId? sireId = null)
        {
            if (cycleId == Guid.Empty) throw new ArgumentException("Cycle ID cannot be empty.", nameof(cycleId));
            if (string.IsNullOrWhiteSpace(speciesCode)) throw new ArgumentException("Species code is required.", nameof(speciesCode));
            if (!Enum.IsDefined(typeof(ReproductiveCycleType), cycleType)) throw new ArgumentOutOfRangeException(nameof(cycleType));
            if (durationHours <= 0) throw new ArgumentOutOfRangeException(nameof(durationHours));
            if (expectedOffspringMinimum < 1 || expectedOffspringMaximum < expectedOffspringMinimum)
                throw new ArgumentOutOfRangeException(nameof(expectedOffspringMinimum));
            CycleId = cycleId;
            DamId = damId;
            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            CycleType = cycleType;
            StartedAt = startedAt;
            DueAt = startedAt.AddHours(durationHours);
            ExpectedOffspringMinimum = expectedOffspringMinimum;
            ExpectedOffspringMaximum = expectedOffspringMaximum;
            SireId = sireId;
            Status = ReproductiveCycleStatus.InProgress;
        }

        public bool IsDue(SimulationTime now) => Status == ReproductiveCycleStatus.InProgress && now >= DueAt;

        public void Complete(SimulationTime now, int actualOffspringCount)
        {
            EnsureInProgress();
            if (now < DueAt) throw new InvalidOperationException("Reproductive cycle cannot complete before its due time.");
            if (actualOffspringCount < ExpectedOffspringMinimum || actualOffspringCount > ExpectedOffspringMaximum)
                throw new ArgumentOutOfRangeException(nameof(actualOffspringCount),
                    "Actual offspring count must fall within the configured expected range.");
            Status = ReproductiveCycleStatus.Completed;
            OutcomeReason = "completed:" + actualOffspringCount;
        }

        public void Abort(string reason)
        {
            EnsureInProgress();
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Abort reason is required.", nameof(reason));
            Status = ReproductiveCycleStatus.Aborted;
            OutcomeReason = reason.Trim();
        }

        private void EnsureInProgress()
        {
            if (Status != ReproductiveCycleStatus.InProgress)
                throw new InvalidOperationException("Only an in-progress reproductive cycle can transition.");
        }
    }
}
