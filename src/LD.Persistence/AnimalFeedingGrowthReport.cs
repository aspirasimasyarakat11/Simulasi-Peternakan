using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Descriptive report joining offered-feed costs and measured apparent disappearance
    /// with two observed weights. It is not a feed-conversion or biological-efficiency claim.
    /// </summary>
    public sealed class AnimalFeedingGrowthReport
    {
        public string AnimalId { get; }
        public long WindowStartHour { get; }
        public long WindowEndHour { get; }
        public AnimalGrowthTrend GrowthTrend { get; }
        public int FeedingEventCount { get; }
        public double TotalOfferedKgAsFed { get; }
        public decimal TotalOfferedFeedCost { get; }
        public string CurrencyCode { get; }
        public int DisappearanceEventCount { get; }
        public double TotalApparentDisappearanceKgAsFed { get; }
        public int FullyMeasuredDisappearanceEventCount { get; }
        public decimal? OfferedFeedCostPerObservedKgGain { get; }

        internal AnimalFeedingGrowthReport(string animalId, long startHour, long endHour,
            AnimalGrowthTrend growthTrend, int feedingEventCount, double offeredKg,
            decimal feedCost, string currencyCode, int disappearanceEventCount,
            double apparentDisappearanceKg, int fullyMeasuredCount, decimal? costPerKgGain)
        {
            AnimalId = animalId;
            WindowStartHour = startHour;
            WindowEndHour = endHour;
            GrowthTrend = growthTrend;
            FeedingEventCount = feedingEventCount;
            TotalOfferedKgAsFed = offeredKg;
            TotalOfferedFeedCost = feedCost;
            CurrencyCode = currencyCode;
            DisappearanceEventCount = disappearanceEventCount;
            TotalApparentDisappearanceKgAsFed = apparentDisappearanceKg;
            FullyMeasuredDisappearanceEventCount = fullyMeasuredCount;
            OfferedFeedCostPerObservedKgGain = costPerKgGain;
        }
    }
}
