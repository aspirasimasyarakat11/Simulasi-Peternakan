using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum PigGestationStage
    {
        Early = 0,
        Mid = 1,
        Late = 2,
        Overdue = 3
    }

    public sealed class PigGestationAssessment
    {
        public long DaysPregnant { get; }
        public PigGestationStage Stage { get; }
        public bool IsBeyondReferenceDueDay { get; }

        internal PigGestationAssessment(long days, PigGestationStage stage, bool overdue)
        {
            DaysPregnant = days;
            Stage = stage;
            IsBeyondReferenceDueDay = overdue;
        }
    }

    public static class PigReproductionProfileFactory
    {
        public static ReproductionProfile CreateGestation(
            long minimumFemaleAgeHours, long minimumMaleAgeHours, long recoveryHours,
            int expectedPigletsMinimum, int expectedPigletsMaximum)
        {
            var biology = PigBiologyProfileFactory.Create();
            if (!biology.TryGetParameter("gestation_average_days", out var duration))
                throw new InvalidOperationException("Pig gestation reference is missing.");
            long hours = checked((long)Math.Round(duration.Value * 24d, MidpointRounding.AwayFromZero));
            return new ReproductionProfile("pig", ReproductiveCycleType.Gestation,
                minimumFemaleAgeHours, minimumMaleAgeHours, hours, recoveryHours,
                expectedPigletsMinimum, expectedPigletsMaximum);
        }
    }

    public sealed class PigGestationAssessmentEngine
    {
        public PigGestationAssessment Assess(SimulationTime bredAt, SimulationTime now,
            SpeciesBiologyProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (profile.SpeciesCode != "pig" ||
                !profile.TryGetParameter("gestation_early_stage_end_day", out var earlyEnd) ||
                !profile.TryGetParameter("gestation_mid_stage_end_day", out var midEnd) ||
                !profile.TryGetParameter("gestation_late_stage_end_day", out var lateEnd))
                throw new InvalidOperationException("A complete swine gestation profile is required.");
            if (now < bredAt) throw new ArgumentException("Assessment time cannot precede breeding.", nameof(now));
            long days = (now.TotalHours - bredAt.TotalHours) / 24;
            PigGestationStage stage;
            if (days <= earlyEnd.Value) stage = PigGestationStage.Early;
            else if (days <= midEnd.Value) stage = PigGestationStage.Mid;
            else if (days <= lateEnd.Value) stage = PigGestationStage.Late;
            else stage = PigGestationStage.Overdue;
            return new PigGestationAssessment(days, stage, days > lateEnd.Value);
        }
    }
}