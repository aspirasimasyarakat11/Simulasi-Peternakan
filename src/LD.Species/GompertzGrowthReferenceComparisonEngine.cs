using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Compares a measured individual with a sourced population Gompertz model.
    /// Unknown birth time, unsupported age, or a different species/breed returns false;
    /// the population reference is never extrapolated.
    /// </summary>
    public sealed class GompertzGrowthReferenceComparisonEngine
    {
        public bool TryCompare(AnimalIdentity identity, AnimalConditionSnapshot condition,
            SourcedGompertzGrowthReference reference, out GompertzGrowthReferenceComparison comparison)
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
            if (ageDays < reference.MinimumAgeDays || ageDays > reference.MaximumAgeDays)
                return false;

            comparison = new GompertzGrowthReferenceComparison(reference, ageDays, condition.LiveWeightKg);
            return true;
        }

        private static bool MatchesSexScope(AnimalSex sex, string scope)
        {
            var normalized = scope.Trim().ToLowerInvariant();
            if (normalized.Contains("unsexed") || normalized.Contains("not separately specified") ||
                normalized.StartsWith("population"))
                return true;
            if (normalized.Contains("female") || normalized.Contains("fill"))
                return sex == AnimalSex.Female;
            if (normalized.Contains("male") || normalized.Contains("colt"))
                return sex == AnimalSex.Male;
            return false;
        }
    }
}
