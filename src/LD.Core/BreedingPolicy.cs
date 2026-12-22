using System;

namespace LivestockDynasty.Core
{
    /// <summary>Data-driven species policy; biological thresholds must come from validated species data.</summary>
    public sealed class BreedingPolicy
    {
        public string SpeciesCode { get; }
        public long MinimumFemaleAgeHours { get; }
        public long MinimumMaleAgeHours { get; }
        public long MaximumFemaleAgeHours { get; }
        public long MaximumMaleAgeHours { get; }
        public double MinimumHealthScore { get; }
        public double MaximumRelationshipCoefficient { get; }

        public BreedingPolicy(string speciesCode, long minimumFemaleAgeHours, long minimumMaleAgeHours,
            long maximumFemaleAgeHours, long maximumMaleAgeHours, double minimumHealthScore,
            double maximumRelationshipCoefficient)
        {
            if (string.IsNullOrWhiteSpace(speciesCode)) throw new ArgumentException("Species code is required.", nameof(speciesCode));
            if (minimumFemaleAgeHours < 0 || minimumMaleAgeHours < 0) throw new ArgumentOutOfRangeException("Minimum breeding age cannot be negative.");
            if (maximumFemaleAgeHours <= minimumFemaleAgeHours || maximumMaleAgeHours <= minimumMaleAgeHours)
                throw new ArgumentException("Maximum breeding ages must exceed minimum ages.");
            if (double.IsNaN(minimumHealthScore) || minimumHealthScore < 0 || minimumHealthScore > 100)
                throw new ArgumentOutOfRangeException(nameof(minimumHealthScore));
            if (double.IsNaN(maximumRelationshipCoefficient) || maximumRelationshipCoefficient < 0 || maximumRelationshipCoefficient > 1)
                throw new ArgumentOutOfRangeException(nameof(maximumRelationshipCoefficient));

            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            MinimumFemaleAgeHours = minimumFemaleAgeHours;
            MinimumMaleAgeHours = minimumMaleAgeHours;
            MaximumFemaleAgeHours = maximumFemaleAgeHours;
            MaximumMaleAgeHours = maximumMaleAgeHours;
            MinimumHealthScore = minimumHealthScore;
            MaximumRelationshipCoefficient = maximumRelationshipCoefficient;
        }
    }
}
