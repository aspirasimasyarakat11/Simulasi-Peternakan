using System;

namespace LivestockDynasty.Core
{
    /// <summary>Validated species data consumed by reproduction services; values are not hard-coded here.</summary>
    public sealed class ReproductionProfile
    {
        public string SpeciesCode { get; }
        public ReproductiveCycleType CycleType { get; }
        public long MinimumFemaleAgeHours { get; }
        public long MinimumMaleAgeHours { get; }
        public long DurationHours { get; }
        public long RecoveryHours { get; }
        public int ExpectedOffspringMinimum { get; }
        public int ExpectedOffspringMaximum { get; }

        public ReproductionProfile(string speciesCode, ReproductiveCycleType cycleType,
            long minimumFemaleAgeHours, long minimumMaleAgeHours, long durationHours,
            long recoveryHours, int expectedOffspringMinimum, int expectedOffspringMaximum)
        {
            if (string.IsNullOrWhiteSpace(speciesCode)) throw new ArgumentException("Species code is required.", nameof(speciesCode));
            if (!Enum.IsDefined(typeof(ReproductiveCycleType), cycleType)) throw new ArgumentOutOfRangeException(nameof(cycleType));
            if (minimumFemaleAgeHours < 0 || minimumMaleAgeHours < 0 || durationHours <= 0 || recoveryHours < 0)
                throw new ArgumentOutOfRangeException(nameof(durationHours));
            if (expectedOffspringMinimum < 1 || expectedOffspringMaximum < expectedOffspringMinimum)
                throw new ArgumentOutOfRangeException(nameof(expectedOffspringMinimum));
            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            CycleType = cycleType;
            MinimumFemaleAgeHours = minimumFemaleAgeHours;
            MinimumMaleAgeHours = minimumMaleAgeHours;
            DurationHours = durationHours;
            RecoveryHours = recoveryHours;
            ExpectedOffspringMinimum = expectedOffspringMinimum;
            ExpectedOffspringMaximum = expectedOffspringMaximum;
        }
    }
}
