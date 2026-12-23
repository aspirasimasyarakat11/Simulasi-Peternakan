using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Descriptive comparison of one measured bird weight against an exact-age,
    /// sourced population performance point. Feed and FCR values remain reference
    /// objectives; they are not inferred from the animal's weight observation.
    /// </summary>
    public sealed class PoultryPerformanceComparison
    {
        public string AnimalId { get; }
        public int AgeDays { get; }
        public double ObservedWeightKg { get; }
        public double ReferenceWeightKg { get; }
        public double ReferenceMinimumWeightKg { get; }
        public double ReferenceMaximumWeightKg { get; }
        public double DeviationKg { get; }
        public double DeviationPercent { get; }
        public bool WithinPublishedWeightRange { get; }
        public double? ReferenceDailyFeedIntakeKg { get; }
        public double? ReferenceCumulativeFeedIntakeKg { get; }
        public double? ReferenceFeedConversionRatio { get; }
        public string SpeciesCode { get; }
        public string BreedId { get; }
        public string SexScope { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }
        public string PopulationScope { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }

        internal PoultryPerformanceComparison(AnimalIdentity animal,
            PoultryPerformanceReference reference, PoultryPerformancePoint point,
            int ageDays, double observedWeightKg)
        {
            AnimalId = animal.Id.ToString();
            AgeDays = ageDays;
            ObservedWeightKg = observedWeightKg;
            ReferenceWeightKg = point.BodyWeightKg;
            ReferenceMinimumWeightKg = point.MinimumWeightKg;
            ReferenceMaximumWeightKg = point.MaximumWeightKg;
            DeviationKg = observedWeightKg - point.BodyWeightKg;
            DeviationPercent = DeviationKg / point.BodyWeightKg * 100.0;
            WithinPublishedWeightRange = observedWeightKg >= point.MinimumWeightKg &&
                observedWeightKg <= point.MaximumWeightKg;
            ReferenceDailyFeedIntakeKg = point.DailyFeedIntakeKg;
            ReferenceCumulativeFeedIntakeKg = point.CumulativeFeedIntakeKg;
            ReferenceFeedConversionRatio = point.FeedConversionRatio;
            SpeciesCode = reference.SpeciesCode;
            BreedId = reference.BreedId;
            SexScope = reference.SexScope;
            SourceTitle = reference.SourceTitle;
            SourceUri = reference.SourceUri;
            SourcePublisher = reference.SourcePublisher;
            PopulationScope = reference.PopulationScope;
            EvidenceGrade = reference.EvidenceGrade;
        }
    }

    /// <summary>
    /// Compares only matching species/line and exact published ages. It does not
    /// interpolate, extrapolate, estimate unknown birth dates, or diagnose health.
    /// </summary>
    public sealed class PoultryPerformanceComparisonEngine
    {
        public bool TryCompare(AnimalIdentity identity, AnimalConditionSnapshot condition,
            PoultryPerformanceReference reference, out PoultryPerformanceComparison comparison)
        {
            if (identity == null) throw new ArgumentNullException(nameof(identity));
            if (condition == null) throw new ArgumentNullException(nameof(condition));
            if (reference == null) throw new ArgumentNullException(nameof(reference));
            comparison = null;

            if (identity.Id != condition.AnimalId)
                throw new InvalidOperationException("Condition snapshot belongs to another animal.");
            if (!identity.BirthTimeKnown)
                return false;
            if (!identity.TryGetAgeHours(condition.ObservedAt, out long ageHours))
                throw new InvalidOperationException("Condition observation predates animal birth.");

            if (!string.Equals(identity.SpeciesCode, reference.SpeciesCode, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(identity.BreedId, reference.BreedId, StringComparison.OrdinalIgnoreCase) ||
                !MatchesSexScope(identity.Sex, reference.SexScope))
                return false;

            long ageDays = ageHours / 24;
            if (ageDays > int.MaxValue) return false;
            var point = reference.FindPoint((int)ageDays);
            if (point == null) return false;

            comparison = new PoultryPerformanceComparison(identity, reference, point,
                (int)ageDays, condition.LiveWeightKg);
            return true;
        }

        private static bool MatchesSexScope(AnimalSex sex, string scope)
        {
            var normalized = scope.Trim().ToLowerInvariant();
            if (normalized.Contains("mixed-sex") || normalized.Contains("as-hatched") ||
                normalized.Contains("population") || normalized.Contains("not separately specified"))
                return true;
            if (normalized.Contains("female") || normalized.Contains("hen"))
                return sex == AnimalSex.Female;
            if (normalized.Contains("male") || normalized.Contains("rooster") ||
                normalized.Contains("drake"))
                return sex == AnimalSex.Male;
            return false;
        }
    }
}
