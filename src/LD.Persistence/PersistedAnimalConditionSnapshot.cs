using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Immutable persisted animal condition observation.</summary>
    public sealed class PersistedAnimalConditionSnapshot
    {
        public string FarmId { get; }
        public AnimalId AnimalId { get; }
        public SimulationTime ObservedAt { get; }
        public double LiveWeightKg { get; }
        public double BodyConditionScore { get; }
        public double HealthScore { get; }
        public double HydrationScore { get; }
        public double StressScore { get; }

        public PersistedAnimalConditionSnapshot(string farmId, AnimalId animalId,
            SimulationTime observedAt, double liveWeightKg, double bodyConditionScore,
            double healthScore, double hydrationScore, double stressScore)
        {
            FarmId = farmId;
            AnimalId = animalId;
            ObservedAt = observedAt;
            LiveWeightKg = liveWeightKg;
            BodyConditionScore = bodyConditionScore;
            HealthScore = healthScore;
            HydrationScore = hydrationScore;
            StressScore = stressScore;
        }
    }
}
