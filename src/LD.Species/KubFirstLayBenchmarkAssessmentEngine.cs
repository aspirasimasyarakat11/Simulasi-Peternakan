using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum ChickenFirstLayBenchmarkStatus
    {
        BelowReference = 0,
        WithinReference = 1,
        AboveReference = 2
    }

    /// <summary>
    /// Compares a measured first-egg event from a KUB-1 hen with published age, body-weight,
    /// and egg-weight ranges. This is a benchmark, not a prediction or mating authorization.
    /// </summary>
    public sealed class KubFirstLayAssessment
    {
        public AnimalId HenId { get; }
        public double ObservedAgeWeeks { get; }
        public ChickenFirstLayBenchmarkStatus AgeStatus { get; }
        public double ObservedBodyWeightKg { get; }
        public ChickenFirstLayBenchmarkStatus BodyWeightStatus { get; }
        public double ObservedFirstEggWeightGrams { get; }
        public ChickenFirstLayBenchmarkStatus FirstEggWeightStatus { get; }
        public double ReferenceAnnualEggCountMinimum { get; }
        public double ReferenceAnnualEggCountMaximum { get; }
        public double ReferenceAverageHenDayPercent { get; }
        public double ReferencePeakHenDayMinimumPercent { get; }
        public double ReferencePeakHenDayMaximumPercent { get; }
        public double ReferenceDailyFeedMinimumGrams { get; }
        public double ReferenceDailyFeedMaximumGrams { get; }

        internal KubFirstLayAssessment(AnimalId henId, double ageWeeks,
            ChickenFirstLayBenchmarkStatus ageStatus, double bodyWeightKg,
            ChickenFirstLayBenchmarkStatus bodyWeightStatus, double eggWeightGrams,
            ChickenFirstLayBenchmarkStatus eggWeightStatus, SpeciesBiologyProfile profile)
        {
            HenId = henId;
            ObservedAgeWeeks = ageWeeks;
            AgeStatus = ageStatus;
            ObservedBodyWeightKg = bodyWeightKg;
            BodyWeightStatus = bodyWeightStatus;
            ObservedFirstEggWeightGrams = eggWeightGrams;
            FirstEggWeightStatus = eggWeightStatus;
            ReferenceAnnualEggCountMinimum = profile.TryGetParameter("kub_layer_annual_egg_count_min", out var annualMin) ? annualMin.Value : 0;
            ReferenceAnnualEggCountMaximum = profile.TryGetParameter("kub_layer_annual_egg_count_max", out var annualMax) ? annualMax.Value : 0;
            ReferenceAverageHenDayPercent = profile.TryGetParameter("kub_layer_hen_day_average_percent", out var average) ? average.Value : 0;
            ReferencePeakHenDayMinimumPercent = profile.TryGetParameter("kub_layer_peak_hen_day_min_percent", out var peakMin) ? peakMin.Value : 0;
            ReferencePeakHenDayMaximumPercent = profile.TryGetParameter("kub_layer_peak_hen_day_max_percent", out var peakMax) ? peakMax.Value : 0;
            ReferenceDailyFeedMinimumGrams = profile.TryGetParameter("kub_layer_daily_feed_min_g", out var feedMin) ? feedMin.Value : 0;
            ReferenceDailyFeedMaximumGrams = profile.TryGetParameter("kub_layer_daily_feed_max_g", out var feedMax) ? feedMax.Value : 0;
        }
    }

    public sealed class KubFirstLayBenchmarkAssessmentEngine
    {
        public KubFirstLayAssessment Assess(AnimalIdentity hen, SimulationTime firstEggObservedAt,
            double measuredBodyWeightKg, double measuredFirstEggWeightGrams,
            SpeciesBiologyProfile chickenProfile)
        {
            if (hen == null) throw new ArgumentNullException(nameof(hen));
            if (chickenProfile == null) throw new ArgumentNullException(nameof(chickenProfile));
            if (hen.SpeciesCode != "chicken" || hen.Sex != AnimalSex.Female || !string.Equals(hen.BreedId, "kub-1", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("KUB-1 first-lay assessment requires a female KUB-1 chicken.");
            if (chickenProfile.SpeciesCode != "chicken")
                throw new InvalidOperationException("A chicken biology profile is required.");
            if (!hen.BirthTimeKnown || !hen.TryGetAgeHours(firstEggObservedAt, out var ageHours) || ageHours <= 0)
                throw new ArgumentException("A known birth time and later first-egg observation are required.", nameof(firstEggObservedAt));
            if (double.IsNaN(measuredBodyWeightKg) || double.IsInfinity(measuredBodyWeightKg) || measuredBodyWeightKg <= 0)
                throw new ArgumentOutOfRangeException(nameof(measuredBodyWeightKg));
            if (double.IsNaN(measuredFirstEggWeightGrams) || double.IsInfinity(measuredFirstEggWeightGrams) || measuredFirstEggWeightGrams <= 0)
                throw new ArgumentOutOfRangeException(nameof(measuredFirstEggWeightGrams));

            var ageMin = Required(chickenProfile, "kub_layer_first_lay_age_min_weeks", "week");
            var ageMax = Required(chickenProfile, "kub_layer_first_lay_age_max_weeks", "week");
            var weightMin = Required(chickenProfile, "kub_layer_first_lay_body_weight_min_kg", "kg");
            var weightMax = Required(chickenProfile, "kub_layer_first_lay_body_weight_max_kg", "kg");
            var eggMin = Required(chickenProfile, "kub_layer_first_egg_weight_min_g", "g");
            var eggMax = Required(chickenProfile, "kub_layer_first_egg_weight_max_g", "g");
            var annualMin = Required(chickenProfile, "kub_layer_annual_egg_count_min", "egg/year");
            var annualMax = Required(chickenProfile, "kub_layer_annual_egg_count_max", "egg/year");
            var henDayMin = Required(chickenProfile, "kub_layer_hen_day_min_percent", "percent");
            var henDayMax = Required(chickenProfile, "kub_layer_hen_day_max_percent", "percent");
            var henDayAverage = Required(chickenProfile, "kub_layer_hen_day_average_percent", "percent");
            var peakMin = Required(chickenProfile, "kub_layer_peak_hen_day_min_percent", "percent");
            var peakMax = Required(chickenProfile, "kub_layer_peak_hen_day_max_percent", "percent");
            var feedMin = Required(chickenProfile, "kub_layer_daily_feed_min_g", "g/day");
            var feedMax = Required(chickenProfile, "kub_layer_daily_feed_max_g", "g/day");

            ValidateRange(ageMin, ageMax);
            ValidateRange(weightMin, weightMax);
            ValidateRange(eggMin, eggMax);
            ValidateRange(annualMin, annualMax);
            ValidateRange(henDayMin, henDayMax);
            ValidateRange(peakMin, peakMax);
            ValidateRange(feedMin, feedMax);
            if (henDayMax.Value > 100 || peakMax.Value > 100 ||
                henDayAverage.Value < henDayMin.Value || henDayAverage.Value > henDayMax.Value)
                throw new InvalidOperationException("KUB-1 hen-day production references are invalid.");

            double ageWeeks = ageHours / 168d;
            return new KubFirstLayAssessment(hen.Id, ageWeeks,
                Classify(ageWeeks, ageMin.Value, ageMax.Value),
                measuredBodyWeightKg, Classify(measuredBodyWeightKg, weightMin.Value, weightMax.Value),
                measuredFirstEggWeightGrams, Classify(measuredFirstEggWeightGrams, eggMin.Value, eggMax.Value),
                chickenProfile);
        }

        private static SpeciesBiologyParameter Required(SpeciesBiologyProfile profile,
            string code, string unit)
        {
            if (!profile.TryGetParameter(code, out var parameter) ||
                parameter.UnitCode != unit ||
                (parameter.EvidenceGrade != BiologicalEvidenceGrade.GovernmentOrUniversity &&
                 parameter.EvidenceGrade != BiologicalEvidenceGrade.PeerReviewed))
                throw new InvalidOperationException("A sourced KUB-1 parameter is missing or invalid: " + code);
            return parameter;
        }

        private static void ValidateRange(SpeciesBiologyParameter minimum, SpeciesBiologyParameter maximum)
        {
            if (minimum.Value <= 0 || maximum.Value < minimum.Value)
                throw new InvalidOperationException("KUB-1 benchmark range is invalid.");
        }

        private static ChickenFirstLayBenchmarkStatus Classify(double value, double minimum, double maximum)
        {
            return value < minimum ? ChickenFirstLayBenchmarkStatus.BelowReference
                : value > maximum ? ChickenFirstLayBenchmarkStatus.AboveReference
                : ChickenFirstLayBenchmarkStatus.WithinReference;
        }
    }
}
