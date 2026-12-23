using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum CattlePostpartumEstrusWindow
    {
        BeforeReferenceWindow = 0,
        WithinReferenceWindow = 1,
        BeyondReferenceWindow = 2
    }

    /// <summary>
    /// Reports the sourced beef-cow postpartum first-estrus reference window.
    /// It does not predict ovulation, confirm estrus, or authorize mating.
    /// </summary>
    public sealed class CattlePostpartumEstrusAssessment
    {
        public long DaysPostpartum { get; }
        public double ReferenceMinimumDays { get; }
        public double ReferenceAverageDays { get; }
        public double ReferenceMaximumDays { get; }
        public CattlePostpartumEstrusWindow Window { get; }

        internal CattlePostpartumEstrusAssessment(long daysPostpartum,
            double minimum, double average, double maximum,
            CattlePostpartumEstrusWindow window)
        {
            DaysPostpartum = daysPostpartum;
            ReferenceMinimumDays = minimum;
            ReferenceAverageDays = average;
            ReferenceMaximumDays = maximum;
            Window = window;
        }
    }

    public sealed class CattlePostpartumEstrusAssessmentEngine
    {
        public CattlePostpartumEstrusAssessment Assess(SimulationTime calvingAt,
            SimulationTime now, SpeciesBiologyProfile beefCattleProfile)
        {
            if (beefCattleProfile == null) throw new ArgumentNullException(nameof(beefCattleProfile));
            if (beefCattleProfile.SpeciesCode != "cattle" ||
                !beefCattleProfile.TryGetParameter("postpartum_first_estrus_min_days", out var minimum) ||
                !beefCattleProfile.TryGetParameter("postpartum_first_estrus_average_days", out var average) ||
                !beefCattleProfile.TryGetParameter("postpartum_first_estrus_max_days", out var maximum))
                throw new InvalidOperationException("A sourced beef-cow postpartum estrus profile is required.");
            if (now < calvingAt)
                throw new ArgumentException("Assessment time cannot precede calving.", nameof(now));
            if (minimum.Value < 0 || average.Value < minimum.Value || maximum.Value < average.Value)
                throw new InvalidOperationException("The postpartum estrus reference window is invalid.");

            long days = (now.TotalHours - calvingAt.TotalHours) / 24;
            var window = days < minimum.Value
                ? CattlePostpartumEstrusWindow.BeforeReferenceWindow
                : days > maximum.Value
                    ? CattlePostpartumEstrusWindow.BeyondReferenceWindow
                    : CattlePostpartumEstrusWindow.WithinReferenceWindow;

            return new CattlePostpartumEstrusAssessment(days,
                minimum.Value, average.Value, maximum.Value, window);
        }
    }
}