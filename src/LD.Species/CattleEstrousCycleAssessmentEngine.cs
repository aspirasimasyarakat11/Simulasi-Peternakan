using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum CattleEstrousCycleWindow
    {
        BeforeReferenceWindow = 0,
        WithinReferenceWindow = 1,
        BeyondReferenceWindow = 2
    }

    /// <summary>
    /// Estimates only the next reference cycle window from a manually observed estrus date.
    /// It does not confirm current estrus, ovulation, fertility, or breeding suitability.
    /// The supplied profile must be the sourced beef-cattle reference profile.
    /// </summary>
    public sealed class CattleEstrousCycleAssessment
    {
        public AnimalId CowId { get; }
        public long DaysSinceObservedEstrus { get; }
        public double ReferenceMinimumDays { get; }
        public double ReferenceAverageDays { get; }
        public double ReferenceMaximumDays { get; }
        public CattleEstrousCycleWindow Window { get; }

        internal CattleEstrousCycleAssessment(AnimalId cowId, long daysSinceObservedEstrus,
            double minimum, double average, double maximum, CattleEstrousCycleWindow window)
        {
            CowId = cowId;
            DaysSinceObservedEstrus = daysSinceObservedEstrus;
            ReferenceMinimumDays = minimum;
            ReferenceAverageDays = average;
            ReferenceMaximumDays = maximum;
            Window = window;
        }
    }

    public sealed class CattleEstrousCycleAssessmentEngine
    {
        public CattleEstrousCycleAssessment Assess(AnimalIdentity cow,
            SimulationTime lastObservedEstrusAt, SimulationTime now,
            SpeciesBiologyProfile beefCattleProfile)
        {
            if (cow == null) throw new ArgumentNullException(nameof(cow));
            if (beefCattleProfile == null) throw new ArgumentNullException(nameof(beefCattleProfile));
            if (cow.SpeciesCode != "cattle" || cow.Sex != AnimalSex.Female)
                throw new InvalidOperationException("Estrous-cycle assessment applies only to female cattle.");
            if (beefCattleProfile.SpeciesCode != "cattle" ||
                !beefCattleProfile.TryGetParameter("estrous_cycle_min_days", out var minimum) ||
                !beefCattleProfile.TryGetParameter("estrous_cycle_average_days", out var average) ||
                !beefCattleProfile.TryGetParameter("estrous_cycle_max_days", out var maximum))
                throw new InvalidOperationException("A sourced beef-cattle estrous-cycle profile is required.");
            if (minimum.Value <= 0 || average.Value < minimum.Value || maximum.Value < average.Value ||
                minimum.UnitCode != "day" || average.UnitCode != "day" || maximum.UnitCode != "day" ||
                minimum.EvidenceGrade != BiologicalEvidenceGrade.GovernmentOrUniversity &&
                minimum.EvidenceGrade != BiologicalEvidenceGrade.PeerReviewed ||
                average.EvidenceGrade != BiologicalEvidenceGrade.GovernmentOrUniversity &&
                average.EvidenceGrade != BiologicalEvidenceGrade.PeerReviewed ||
                maximum.EvidenceGrade != BiologicalEvidenceGrade.GovernmentOrUniversity &&
                maximum.EvidenceGrade != BiologicalEvidenceGrade.PeerReviewed)
                throw new InvalidOperationException("The estrous-cycle reference is invalid or insufficiently evidenced.");
            if (now < lastObservedEstrusAt)
                throw new ArgumentException("Assessment time cannot precede the observed estrus date.", nameof(now));

            long days = (now.TotalHours - lastObservedEstrusAt.TotalHours) / 24;
            var window = days < minimum.Value
                ? CattleEstrousCycleWindow.BeforeReferenceWindow
                : days > maximum.Value
                    ? CattleEstrousCycleWindow.BeyondReferenceWindow
                    : CattleEstrousCycleWindow.WithinReferenceWindow;

            return new CattleEstrousCycleAssessment(cow.Id, days, minimum.Value,
                average.Value, maximum.Value, window);
        }
    }
}
