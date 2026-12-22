using System;

namespace LivestockDynasty.Core
{
    /// <summary>Configurable laying rules; values must be supplied by a reviewed species/breed profile.</summary>
    public sealed class AvianLayingProfile
    {
        public string SpeciesCode { get; }
        public long MinimumLayingAgeDays { get; }
        public long LayingIntervalHours { get; }
        public double MinimumBodyConditionScore { get; }
        public double MaximumBodyConditionScore { get; }
        public double MinimumHealthScore { get; }
        public double MinimumHydrationScore { get; }
        public double MaximumStressScore { get; }
        public long MaximumConditionAgeHours { get; }

        public AvianLayingProfile(string speciesCode, long minimumLayingAgeDays,
            long layingIntervalHours, double minimumBodyConditionScore,
            double maximumBodyConditionScore, double minimumHealthScore,
            double minimumHydrationScore, double maximumStressScore,
            long maximumConditionAgeHours)
        {
            if (string.IsNullOrWhiteSpace(speciesCode))
                throw new ArgumentException("Species code is required.", nameof(speciesCode));
            speciesCode = speciesCode.Trim().ToLowerInvariant();
            if (speciesCode != "chicken" && speciesCode != "duck")
                throw new ArgumentException("Avian laying profile supports chicken and duck only.", nameof(speciesCode));
            if (minimumLayingAgeDays < 1) throw new ArgumentOutOfRangeException(nameof(minimumLayingAgeDays));
            if (layingIntervalHours < 1) throw new ArgumentOutOfRangeException(nameof(layingIntervalHours));
            if (double.IsNaN(minimumBodyConditionScore) || double.IsInfinity(minimumBodyConditionScore) ||
                double.IsNaN(maximumBodyConditionScore) || double.IsInfinity(maximumBodyConditionScore) ||
                minimumBodyConditionScore < 0 || maximumBodyConditionScore > 5 ||
                minimumBodyConditionScore > maximumBodyConditionScore)
                throw new ArgumentOutOfRangeException(nameof(minimumBodyConditionScore));
            ValidateScore(minimumHealthScore, nameof(minimumHealthScore));
            ValidateScore(minimumHydrationScore, nameof(minimumHydrationScore));
            ValidateScore(maximumStressScore, nameof(maximumStressScore));
            if (maximumConditionAgeHours < 0) throw new ArgumentOutOfRangeException(nameof(maximumConditionAgeHours));
            SpeciesCode = speciesCode;
            MinimumLayingAgeDays = minimumLayingAgeDays;
            LayingIntervalHours = layingIntervalHours;
            MinimumBodyConditionScore = minimumBodyConditionScore;
            MaximumBodyConditionScore = maximumBodyConditionScore;
            MinimumHealthScore = minimumHealthScore;
            MinimumHydrationScore = minimumHydrationScore;
            MaximumStressScore = maximumStressScore;
            MaximumConditionAgeHours = maximumConditionAgeHours;
        }

        private static void ValidateScore(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0 || value > 100)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}
