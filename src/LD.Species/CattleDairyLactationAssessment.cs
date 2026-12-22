using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum DairyLactationStage
    {
        Transition = 0,
        Early = 1,
        Mid = 2,
        Late = 3,
        Extended = 4
    }

    /// <summary>Stage assessment only; it does not invent a milk-yield curve.</summary>
    public sealed class DairyLactationAssessment
    {
        public long DaysInMilk { get; }
        public DairyLactationStage Stage { get; }
        public bool IsWithinExpectedPeakWindow { get; }
        public bool IsBeyondReferenceLactationLength { get; }

        internal DairyLactationAssessment(long daysInMilk, DairyLactationStage stage,
            bool isWithinExpectedPeakWindow, bool isBeyondReferenceLactationLength)
        {
            DaysInMilk = daysInMilk;
            Stage = stage;
            IsWithinExpectedPeakWindow = isWithinExpectedPeakWindow;
            IsBeyondReferenceLactationLength = isBeyondReferenceLactationLength;
        }
    }

    public sealed class CattleDairyLactationAssessmentEngine
    {
        public DairyLactationAssessment Assess(SimulationTime calvingAt,
            SimulationTime now, SpeciesBiologyProfile profile, int lactationNumber)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (profile.SpeciesCode != "cattle" ||
                !profile.TryGetParameter("dairy_lactation_reference_days", out var lactationLength) ||
                !profile.TryGetParameter("dairy_early_lactation_start_day", out var earlyStart) ||
                !profile.TryGetParameter("dairy_early_lactation_end_day", out var earlyEnd) ||
                !profile.TryGetParameter("dairy_mid_lactation_end_day", out var midEnd) ||
                !profile.TryGetParameter("dairy_peak_milk_day_min", out var maturePeakMin) ||
                !profile.TryGetParameter("dairy_peak_milk_day_max", out var maturePeakMax) ||
                !profile.TryGetParameter("dairy_first_lactation_peak_day_min", out var firstPeakMin) ||
                !profile.TryGetParameter("dairy_first_lactation_peak_day_max", out var firstPeakMax))
                throw new InvalidOperationException("A complete dairy-cattle lactation profile is required.");
            if (lactationNumber < 1) throw new ArgumentOutOfRangeException(nameof(lactationNumber));
            if (now < calvingAt) throw new ArgumentException("Assessment time cannot precede calving.", nameof(now));

            long days = (now.TotalHours - calvingAt.TotalHours) / 24;
            DairyLactationStage stage;
            if (days < earlyStart.Value) stage = DairyLactationStage.Transition;
            else if (days <= earlyEnd.Value) stage = DairyLactationStage.Early;
            else if (days <= midEnd.Value) stage = DairyLactationStage.Mid;
            else if (days <= lactationLength.Value) stage = DairyLactationStage.Late;
            else stage = DairyLactationStage.Extended;

            double peakMin = lactationNumber == 1 ? firstPeakMin.Value : maturePeakMin.Value;
            double peakMax = lactationNumber == 1 ? firstPeakMax.Value : maturePeakMax.Value;
            bool inPeak = days >= peakMin && days <= peakMax;

            return new DairyLactationAssessment(days, stage, inPeak, days > lactationLength.Value);
        }
    }
}