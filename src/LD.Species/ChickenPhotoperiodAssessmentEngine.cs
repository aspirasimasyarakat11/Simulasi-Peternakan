using System;

namespace LivestockDynasty.Species
{
    public enum ChickenPhotoperiodStatus
    {
        BelowReference = 0,
        WithinReference = 1,
        AboveReference = 2
    }

    public sealed class ChickenPhotoperiodAssessment
    {
        public double DailyLightHours { get; }
        public double ReferenceMinimumHours { get; }
        public double ReferenceMaximumHours { get; }
        public ChickenPhotoperiodStatus Status { get; }

        internal ChickenPhotoperiodAssessment(double actual, double minimum,
            double maximum, ChickenPhotoperiodStatus status)
        {
            DailyLightHours = actual;
            ReferenceMinimumHours = minimum;
            ReferenceMaximumHours = maximum;
            Status = status;
        }
    }

    /// <summary>Assesses layer photoperiod against sourced extension guidance; it does not force egg laying.</summary>
    public sealed class ChickenPhotoperiodAssessmentEngine
    {
        public ChickenPhotoperiodAssessment Assess(double dailyLightHours,
            SpeciesBiologyProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (double.IsNaN(dailyLightHours) || double.IsInfinity(dailyLightHours) ||
                dailyLightHours < 0 || dailyLightHours > 24)
                throw new ArgumentOutOfRangeException(nameof(dailyLightHours));
            if (profile.SpeciesCode != "chicken" ||
                !profile.TryGetParameter("laying_light_hours_min", out var minimum) ||
                !profile.TryGetParameter("laying_light_hours_max", out var maximum))
                throw new InvalidOperationException("A sourced chicken laying photoperiod profile is required.");

            var status = dailyLightHours < minimum.Value
                ? ChickenPhotoperiodStatus.BelowReference
                : dailyLightHours > maximum.Value
                    ? ChickenPhotoperiodStatus.AboveReference
                    : ChickenPhotoperiodStatus.WithinReference;
            return new ChickenPhotoperiodAssessment(dailyLightHours,
                minimum.Value, maximum.Value, status);
        }
    }
}