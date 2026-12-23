using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Read model for a durable mammalian gestation cycle.</summary>
    public sealed class PersistedMammalianReproductiveCycle
    {
        public Guid CycleId { get; }
        public string FarmId { get; }
        public AnimalId DamId { get; }
        public AnimalId SireId { get; }
        public string SpeciesCode { get; }
        public ReproductiveCycleType CycleType { get; }
        public SimulationTime StartedAt { get; }
        public SimulationTime DueAt { get; }
        public int ExpectedOffspringMinimum { get; }
        public int ExpectedOffspringMaximum { get; }
        public long RecoveryHours { get; }
        public ReproductiveCycleStatus Status { get; }
        public string OutcomeReason { get; }
        public SimulationTime? EndedAt { get; }
        public SimulationTime? NextEligibleAt { get; }
        public MammalianBreedingPolicySnapshot PolicySnapshot { get; }

        internal PersistedMammalianReproductiveCycle(Guid cycleId, string farmId,
            AnimalId damId, AnimalId sireId, string speciesCode, ReproductiveCycleType cycleType,
            SimulationTime startedAt, SimulationTime dueAt, int expectedMinimum,
            int expectedMaximum, long recoveryHours, ReproductiveCycleStatus status,
            string outcomeReason, SimulationTime? endedAt, SimulationTime? nextEligibleAt,
            MammalianBreedingPolicySnapshot policySnapshot)
        {
            CycleId = cycleId;
            FarmId = farmId;
            DamId = damId;
            SireId = sireId;
            SpeciesCode = speciesCode;
            CycleType = cycleType;
            StartedAt = startedAt;
            DueAt = dueAt;
            ExpectedOffspringMinimum = expectedMinimum;
            ExpectedOffspringMaximum = expectedMaximum;
            RecoveryHours = recoveryHours;
            Status = status;
            OutcomeReason = outcomeReason;
            EndedAt = endedAt;
            NextEligibleAt = nextEligibleAt;
            PolicySnapshot = policySnapshot;
        }
    }
}
