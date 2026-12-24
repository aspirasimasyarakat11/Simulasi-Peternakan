using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Descriptive report joining offered-feed costs and measured apparent disappearance
    /// with two observed weights. Apparent disappearance is not voluntary intake or FCR.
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
        public double TotalApparentDryMatterDisappearanceKg { get; }
        public double TotalCrudeProteinDisappearedGrams { get; }
        public double TotalMetabolizableEnergyDisappearedMj { get; }
        public int FullyMeasuredDisappearanceEventCount { get; }
        public bool AllDisappearanceLossesMeasured { get; }
        public decimal? OfferedFeedCostPerObservedKgGain { get; }
        public double? ApparentDryMatterDisappearancePerObservedKgGain { get; }

        internal AnimalFeedingGrowthReport(string animalId, long startHour, long endHour,
            AnimalGrowthTrend growthTrend, int feedingEventCount, double offeredKg,
            decimal feedCost, string currencyCode, int disappearanceEventCount,
            double apparentDisappearanceKg, double apparentDryMatterKg,
            double crudeProteinGrams, double metabolizableEnergyMj,
            int fullyMeasuredCount, bool allLossesMeasured, decimal? costPerKgGain,
            double? apparentDryMatterPerKgGain)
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
            TotalApparentDryMatterDisappearanceKg = apparentDryMatterKg;
            TotalCrudeProteinDisappearedGrams = crudeProteinGrams;
            TotalMetabolizableEnergyDisappearedMj = metabolizableEnergyMj;
            FullyMeasuredDisappearanceEventCount = fullyMeasuredCount;
            AllDisappearanceLossesMeasured = allLossesMeasured;
            OfferedFeedCostPerObservedKgGain = costPerKgGain;
            ApparentDryMatterDisappearancePerObservedKgGain = apparentDryMatterPerKgGain;
        }
    }
}