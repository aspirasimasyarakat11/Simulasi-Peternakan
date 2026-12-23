using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Compares an individual measured weight with a sourced population age-band.
    /// Unsupported species, breed, sex scope, age, or unknown birth time returns false;
    /// no interpolation, extrapolation, or age estimate is invented.
    /// </summary>
    public sealed class GrowthReferenceComparisonEngine
    {
        public bool TryCompare(AnimalIdentity identity, AnimalConditionSnapshot condition,
            AgeBandGrowthReference reference, out GrowthReferenceComparison comparison)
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
            var benchmark = reference.FindBenchmark(ageDays);
            if (benchmark == null) return false;

            comparison = new GrowthReferenceComparison(reference, benchmark, ageDays, condition.LiveWeightKg);
            return true;
        }

        private static bool MatchesSexScope(AnimalSex sex, string scope)
        {
            var normalized = scope.Trim().ToLowerInvariant();
            if (normalized.Contains("not separately specified") || normalized.StartsWith("population") ||
                normalized.Contains("as-hatched") || normalized.Contains("mixed-sex"))
                return true;
            if (normalized.Contains("female") || normalized.Contains("fill"))
                return sex == AnimalSex.Female;
            if (normalized.Contains("male") || normalized.Contains("colt"))
                return sex == AnimalSex.Male;
            return false;
        }
    }
}