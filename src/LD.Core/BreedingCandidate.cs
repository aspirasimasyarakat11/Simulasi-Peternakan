using System;

namespace LivestockDynasty.Core
{
    /// <summary>Current, non-genetic eligibility state of an individual breeding animal.</summary>
    public sealed class BreedingCandidate
    {
        public AnimalIdentity Identity { get; }
        public AnimalLifecycleStatus LifecycleStatus { get; }
        public double HealthScore { get; }
        public bool IsPregnant { get; }
        public SimulationTime NextEligibleTime { get; }

        public BreedingCandidate(AnimalIdentity identity, AnimalLifecycleStatus lifecycleStatus,
            double healthScore, bool isPregnant, SimulationTime nextEligibleTime)
        {
            Identity = identity ?? throw new ArgumentNullException(nameof(identity));
            if (!Enum.IsDefined(typeof(AnimalLifecycleStatus), lifecycleStatus))
                throw new ArgumentOutOfRangeException(nameof(lifecycleStatus));
            if (double.IsNaN(healthScore) || double.IsInfinity(healthScore) || healthScore < 0 || healthScore > 100)
                throw new ArgumentOutOfRangeException(nameof(healthScore));
            LifecycleStatus = lifecycleStatus;
            HealthScore = healthScore;
            IsPregnant = isPregnant;
            NextEligibleTime = nextEligibleTime;
        }
    }
}
