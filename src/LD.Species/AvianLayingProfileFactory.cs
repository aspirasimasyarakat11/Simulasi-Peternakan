using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Builds laying profiles from published chicken onset references. Egg interval and
    /// condition thresholds remain breed/farm inputs; duck onset remains explicitly configurable.
    /// </summary>
    public static class AvianLayingProfileFactory
    {
        public static AvianLayingProfile CreateCommercialChickenLayer(
            long layingIntervalHours, double minimumBodyConditionScore,
            double maximumBodyConditionScore, double minimumHealthScore,
            double minimumHydrationScore, double maximumStressScore,
            long maximumConditionAgeHours)
        {
            return new AvianLayingProfile("chicken", 140, layingIntervalHours,
                minimumBodyConditionScore, maximumBodyConditionScore, minimumHealthScore,
                minimumHydrationScore, maximumStressScore, maximumConditionAgeHours);
        }

        public static AvianLayingProfile CreateBackyardChickenLayer(
            long layingIntervalHours, double minimumBodyConditionScore,
            double maximumBodyConditionScore, double minimumHealthScore,
            double minimumHydrationScore, double maximumStressScore,
            long maximumConditionAgeHours)
        {
            return new AvianLayingProfile("chicken", 180, layingIntervalHours,
                minimumBodyConditionScore, maximumBodyConditionScore, minimumHealthScore,
                minimumHydrationScore, maximumStressScore, maximumConditionAgeHours);
        }

        public static AvianLayingProfile CreateDuckLayer(
            long evidenceReviewedMinimumLayingAgeDays, long layingIntervalHours,
            double minimumBodyConditionScore, double maximumBodyConditionScore,
            double minimumHealthScore, double minimumHydrationScore,
            double maximumStressScore, long maximumConditionAgeHours)
        {
            return new AvianLayingProfile("duck", evidenceReviewedMinimumLayingAgeDays,
                layingIntervalHours, minimumBodyConditionScore, maximumBodyConditionScore,
                minimumHealthScore, minimumHydrationScore, maximumStressScore,
                maximumConditionAgeHours);
        }
    }
}