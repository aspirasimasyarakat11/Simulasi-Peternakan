using System;

namespace LivestockDynasty.Core
{
    /// <summary>A dated, measured live-weight observation without inferred condition scores.</summary>
    public sealed class AnimalWeightObservation
    {
        public AnimalId AnimalId { get; }
        public SimulationTime ObservedAt { get; }
        public double WeightKg { get; }

        public AnimalWeightObservation(AnimalId animalId, SimulationTime observedAt, double weightKg)
        {
            if (animalId == default) throw new ArgumentException("Animal ID is required.", nameof(animalId));
            if (double.IsNaN(weightKg) || double.IsInfinity(weightKg) || weightKg <= 0)
                throw new ArgumentOutOfRangeException(nameof(weightKg));
            AnimalId = animalId;
            ObservedAt = observedAt;
            WeightKg = weightKg;
        }
    }
}