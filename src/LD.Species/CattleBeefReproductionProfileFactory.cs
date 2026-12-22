using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Adapts the sourced beef-cattle gestation reference into the runtime reproduction
    /// profile. Age, recovery, and offspring-count rules remain explicit inputs because
    /// this reference source does not establish universal values for those settings.
    /// </summary>
    public static class CattleBeefReproductionProfileFactory
    {
        public static ReproductionProfile CreateGestationProfile(
            long minimumFemaleAgeHours,
            long minimumMaleAgeHours,
            long recoveryHours,
            int expectedOffspringMinimum,
            int expectedOffspringMaximum)
        {
            var biology = CattleBeefBiologyProfileFactory.Create();
            if (!biology.TryGetParameter("gestation_average_days", out var gestation))
                throw new InvalidOperationException("The beef-cattle profile is missing its gestation average.");

            if (gestation.Value <= 0 || gestation.Value > long.MaxValue / 24d)
                throw new InvalidOperationException("The sourced gestation duration cannot be represented in simulation hours.");

            long durationHours = checked((long)Math.Round(gestation.Value * 24d,
                MidpointRounding.AwayFromZero));

            return new ReproductionProfile("cattle", ReproductiveCycleType.Gestation,
                minimumFemaleAgeHours, minimumMaleAgeHours, durationHours, recoveryHours,
                expectedOffspringMinimum, expectedOffspringMaximum);
        }
    }
}