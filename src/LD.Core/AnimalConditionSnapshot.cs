using System;

namespace LivestockDynasty.Core
{
    /// <summary>Current phenotype/condition observations; deliberately separate from genotype.</summary>
    public sealed class AnimalConditionSnapshot
    {
        public AnimalId AnimalId { get; }
        public SimulationTime ObservedAt { get; }
        public double LiveWeightKg { get; }
        public double BodyConditionScore { get; }
        public double HealthScore { get; }
        public double HydrationScore { get; }
        public double StressScore { get; }

        public AnimalConditionSnapshot(AnimalId animalId, SimulationTime observedAt,
            double liveWeightKg, double bodyConditionScore, double healthScore,
            double hydrationScore, double stressScore)
        {
            ValidateRange(liveWeightKg, 0.001, 100000, nameof(liveWeightKg));
            ValidateRange(bodyConditionScore, 0, 5, nameof(bodyConditionScore));
            ValidateRange(healthScore, 0, 100, nameof(healthScore));
            ValidateRange(hydrationScore, 0, 100, nameof(hydrationScore));
            ValidateRange(stressScore, 0, 100, nameof(stressScore));
            AnimalId = animalId;
            ObservedAt = observedAt;
            LiveWeightKg = liveWeightKg;
            BodyConditionScore = bodyConditionScore;
            HealthScore = healthScore;
            HydrationScore = hydrationScore;
            StressScore = stressScore;
        }

        private static void ValidateRange(double value, double min, double max, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < min || value > max)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}
