using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum DairyDryPeriodReadiness
    {
        TooEarlyForReferenceWindow = 0,
        WithinReferenceWindow = 1,
        ShorterThanReferenceWindow = 2,
        ExpectedCalvingDatePassed = 3
    }

    /// <summary>
    /// Describes the interval from assessment to an estimated next calving date against
    /// a general dairy-cow dry-period reference. It is a planning indicator, not a
    /// veterinary instruction or a guarantee that an individual cow should be dried off.
    /// </summary>
    public sealed class DairyDryPeriodAssessment
    {
        public AnimalId CowId { get; }
        public long DaysUntilExpectedCalving { get; }
        public double ReferenceMinimumDays { get; }
        public double ReferenceMaximumDays { get; }
        public DairyDryPeriodReadiness Readiness { get; }

        internal DairyDryPeriodAssessment(AnimalId cowId, long daysUntilExpectedCalving,
            double minimum, double maximum, DairyDryPeriodReadiness readiness)
        {
            CowId = cowId;
            DaysUntilExpectedCalving = daysUntilExpectedCalving;
            ReferenceMinimumDays = minimum;
            ReferenceMaximumDays = maximum;
            Readiness = readiness;
        }
    }

    public sealed class DairyDryPeriodAssessmentEngine
    {
        public DairyDryPeriodAssessment Assess(AnimalIdentity cow,
            SimulationTime expectedNextCalvingAt, SimulationTime now,
            SpeciesBiologyProfile dairyProfile)
        {
            if (cow == null) throw new ArgumentNullException(nameof(cow));
            if (dairyProfile == null) throw new ArgumentNullException(nameof(dairyProfile));
            if (cow.SpeciesCode != "cattle" || cow.Sex != AnimalSex.Female)
                throw new InvalidOperationException("Dairy dry-period assessment applies only to female cattle.");
            if (dairyProfile.SpeciesCode != "cattle" ||
                !dairyProfile.TryGetParameter("dairy_dry_period_min_days", out var minimum) ||
                !dairyProfile.TryGetParameter("dairy_dry_period_max_days", out var maximum))
                throw new InvalidOperationException("A sourced dairy-cattle dry-period profile is required.");
            if (minimum.Value <= 0 || maximum.Value < minimum.Value ||
                minimum.UnitCode != "day" || maximum.UnitCode != "day" ||
                minimum.EvidenceGrade != BiologicalEvidenceGrade.GovernmentOrUniversity &&
                minimum.EvidenceGrade != BiologicalEvidenceGrade.PeerReviewed ||
                maximum.EvidenceGrade != BiologicalEvidenceGrade.GovernmentOrUniversity &&
                maximum.EvidenceGrade != BiologicalEvidenceGrade.PeerReviewed)
                throw new InvalidOperationException("The dairy dry-period reference is invalid or insufficiently evidenced.");

            if (expectedNextCalvingAt < now)
            {
                return new DairyDryPeriodAssessment(cow.Id, 0, minimum.Value,
                    maximum.Value, DairyDryPeriodReadiness.ExpectedCalvingDatePassed);
            }

            long daysUntilCalving = (expectedNextCalvingAt.TotalHours - now.TotalHours) / 24;
            DairyDryPeriodReadiness readiness;
            if (daysUntilCalving > maximum.Value)
                readiness = DairyDryPeriodReadiness.TooEarlyForReferenceWindow;
            else if (daysUntilCalving >= minimum.Value)
                readiness = DairyDryPeriodReadiness.WithinReferenceWindow;
            else
                readiness = DairyDryPeriodReadiness.ShorterThanReferenceWindow;

            return new DairyDryPeriodAssessment(cow.Id, daysUntilCalving,
                minimum.Value, maximum.Value, readiness);
        }
    }
}
