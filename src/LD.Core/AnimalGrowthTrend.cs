namespace LivestockDynasty.Core
{
    /// <summary>
    /// A descriptive comparison of two measured weights for the same animal.
    /// This is an observed trend, not a diagnosis or a prediction of future growth.
    /// </summary>
    public sealed class AnimalGrowthTrend
    {
        public AnimalId AnimalId { get; }
        public SimulationTime PreviousObservedAt { get; }
        public SimulationTime CurrentObservedAt { get; }
        public double PreviousWeightKg { get; }
        public double CurrentWeightKg { get; }
        public long ElapsedHours { get; }
        public double WeightChangeKg { get; }
        public double WeightChangePercent { get; }
        public double AverageDailyGainKg { get; }

        internal AnimalGrowthTrend(AnimalId animalId, SimulationTime previousObservedAt,
            SimulationTime currentObservedAt, double previousWeightKg, double currentWeightKg)
        {
            AnimalId = animalId;
            PreviousObservedAt = previousObservedAt;
            CurrentObservedAt = currentObservedAt;
            PreviousWeightKg = previousWeightKg;
            CurrentWeightKg = currentWeightKg;
            ElapsedHours = currentObservedAt.TotalHours - previousObservedAt.TotalHours;
            WeightChangeKg = currentWeightKg - previousWeightKg;
            WeightChangePercent = WeightChangeKg / previousWeightKg * 100.0;
            AverageDailyGainKg = WeightChangeKg / (ElapsedHours / 24.0);
        }
    }
}
