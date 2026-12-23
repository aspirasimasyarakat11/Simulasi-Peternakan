using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Adapts the sourced general horse gestation average to the runtime profile.
    /// Breeding ages, postpartum recovery and foal-count policy remain explicit
    /// configuration because the general source does not establish universal values.
    /// </summary>
    public static class HorseReproductionProfileFactory
    {
        public static ReproductionProfile CreateGestationProfile(
            long minimumFemaleAgeHours, long minimumMaleAgeHours, long recoveryHours,
            int expectedFoalsMinimum, int expectedFoalsMaximum)
        {
            var biology = HorseBiologyProfileFactory.Create();
            if (!biology.TryGetParameter("gestation_average_days", out var gestation))
                throw new InvalidOperationException("The horse biology profile is missing its gestation average.");
            if (gestation.Value <= 0 || gestation.Value > long.MaxValue / 24d)
                throw new InvalidOperationException("The sourced horse gestation duration cannot be represented in simulation hours.");

            long durationHours = checked((long)Math.Round(gestation.Value * 24d,
                MidpointRounding.AwayFromZero));
            return new ReproductionProfile("horse", ReproductiveCycleType.Gestation,
                minimumFemaleAgeHours, minimumMaleAgeHours, durationHours, recoveryHours,
                expectedFoalsMinimum, expectedFoalsMaximum);
        }
    }
}
