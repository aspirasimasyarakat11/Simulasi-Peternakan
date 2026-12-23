using System;

namespace LivestockDynasty.Species
{
    public enum CattleHeiferWeightReadiness
    {
        BelowTarget = 0,
        WithinTarget = 1,
        AboveTarget = 2
    }

    /// <summary>
    /// Assesses only the sourced mature-weight percentage target for beef replacement heifers.
    /// This is not a complete breeding-eligibility or pregnancy diagnosis.
    /// </summary>
    public sealed class CattleHeiferBreedingReadinessAssessment
    {
        public double CurrentWeightKg { get; }
        public double EstimatedMatureWeightKg { get; }
        public double MatureWeightPercentage { get; }
        public double TargetMinimumPercentage { get; }
        public double TargetMaximumPercentage { get; }
        public CattleHeiferWeightReadiness WeightReadiness { get; }

        internal CattleHeiferBreedingReadinessAssessment(double currentWeightKg,
            double estimatedMatureWeightKg, double matureWeightPercentage,
            double targetMinimumPercentage, double targetMaximumPercentage,
            CattleHeiferWeightReadiness weightReadiness)
        {
            CurrentWeightKg = currentWeightKg;
            EstimatedMatureWeightKg = estimatedMatureWeightKg;
            MatureWeightPercentage = matureWeightPercentage;
            TargetMinimumPercentage = targetMinimumPercentage;
            TargetMaximumPercentage = targetMaximumPercentage;
            WeightReadiness = weightReadiness;
        }
    }

    public sealed class CattleHeiferBreedingReadinessEngine
    {
        public CattleHeiferBreedingReadinessAssessment Assess(
            double currentWeightKg, double estimatedMatureWeightKg,
            SpeciesBiologyProfile beefCattleProfile)
        {
            if (beefCattleProfile == null) throw new ArgumentNullException(nameof(beefCattleProfile));
            if (beefCattleProfile.SpeciesCode != "cattle" ||
                !beefCattleProfile.TryGetParameter("heifer_target_mature_weight_min_percent", out var minimum) ||
                !beefCattleProfile.TryGetParameter("heifer_target_mature_weight_max_percent", out var maximum))
                throw new InvalidOperationException("A sourced beef-cattle heifer weight-target profile is required.");
            if (!IsFinitePositive(currentWeightKg))
                throw new ArgumentOutOfRangeException(nameof(currentWeightKg));
            if (!IsFinitePositive(estimatedMatureWeightKg))
                throw new ArgumentOutOfRangeException(nameof(estimatedMatureWeightKg));
            if (minimum.Value <= 0 || maximum.Value < minimum.Value || maximum.Value > 100)
                throw new InvalidOperationException("The heifer mature-weight target range is invalid.");

            double percentage = currentWeightKg / estimatedMatureWeightKg * 100d;
            var readiness = percentage < minimum.Value
                ? CattleHeiferWeightReadiness.BelowTarget
                : percentage > maximum.Value
                    ? CattleHeiferWeightReadiness.AboveTarget
                    : CattleHeiferWeightReadiness.WithinTarget;

            return new CattleHeiferBreedingReadinessAssessment(currentWeightKg,
                estimatedMatureWeightKg, percentage, minimum.Value, maximum.Value, readiness);
        }

        private static bool IsFinitePositive(double value) =>
            !double.IsNaN(value) && !double.IsInfinity(value) && value > 0;
    }
}