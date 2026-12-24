namespace LivestockDynasty.Core
{
    public enum FeedConversionAssessmentStatus
    {
        NoRecordedFeed = 0,
        NonPositiveWeightGain = 1,
        Calculated = 2
    }

    /// <summary>
    /// Feed conversion calculated from recorded individual feed events and measured live-weight gain.
    /// The ratio is kg dry matter consumed per kg live-weight gain over the exact observation interval.
    /// Feed cost per kg gain uses the currency recorded by the farm ledger.
    /// </summary>
    public sealed class AnimalFeedConversionAssessment
    {
        public AnimalId AnimalId { get; }
        public SimulationTime StartTime { get; }
        public SimulationTime EndTime { get; }
        public long ElapsedHours { get; }
        public double WeightGainKg { get; }
        public double TotalFeedAsFedKg { get; }
        public double TotalFeedDryMatterKg { get; }
        public decimal TotalFeedCost { get; }
        public int FeedingEventCount { get; }
        public double? DryMatterFeedConversionRatio { get; }
        public double? FeedCostPerKgWeightGain { get; }
        public FeedConversionAssessmentStatus Status { get; }

        internal AnimalFeedConversionAssessment(AnimalId animalId, SimulationTime startTime,
            SimulationTime endTime, double weightGainKg, double totalFeedAsFedKg,
            double totalFeedDryMatterKg, decimal totalFeedCost, int feedingEventCount)
        {
            AnimalId = animalId;
            StartTime = startTime;
            EndTime = endTime;
            ElapsedHours = endTime.TotalHours - startTime.TotalHours;
            WeightGainKg = weightGainKg;
            TotalFeedAsFedKg = totalFeedAsFedKg;
            TotalFeedDryMatterKg = totalFeedDryMatterKg;
            TotalFeedCost = totalFeedCost;
            FeedingEventCount = feedingEventCount;
            if (feedingEventCount == 0)
            {
                Status = FeedConversionAssessmentStatus.NoRecordedFeed;
                DryMatterFeedConversionRatio = null;
                FeedCostPerKgWeightGain = null;
            }
            else if (weightGainKg <= 0 || totalFeedDryMatterKg <= 0)
            {
                Status = FeedConversionAssessmentStatus.NonPositiveWeightGain;
                DryMatterFeedConversionRatio = null;
                FeedCostPerKgWeightGain = null;
            }
            else
            {
                Status = FeedConversionAssessmentStatus.Calculated;
                DryMatterFeedConversionRatio = totalFeedDryMatterKg / weightGainKg;
                FeedCostPerKgWeightGain = (double)totalFeedCost / weightGainKg;
            }
        }
    }
}