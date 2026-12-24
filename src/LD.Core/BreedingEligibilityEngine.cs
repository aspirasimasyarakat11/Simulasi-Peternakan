using System;

namespace LivestockDynasty.Core
{
    /// <summary>Checks age, sex, species, lifecycle, health, pregnancy, cooldown, and kinship gates.</summary>
    public sealed class BreedingEligibilityEngine
    {
        public BreedingPairAssessment Assess(BreedingCandidate female, BreedingCandidate male,
            BreedingPolicy policy, SimulationTime currentTime, PedigreeAnalysis pedigree)
        {
            if (female == null) throw new ArgumentNullException(nameof(female));
            if (male == null) throw new ArgumentNullException(nameof(male));
            if (policy == null) throw new ArgumentNullException(nameof(policy));
            if (pedigree == null) throw new ArgumentNullException(nameof(pedigree));

            if (female.Identity.Sex != AnimalSex.Female || male.Identity.Sex != AnimalSex.Male)
                return Reject("sex_mismatch", "Breeding pair must contain one female and one male.");
            if (!string.Equals(female.Identity.SpeciesCode, policy.SpeciesCode, StringComparison.Ordinal) ||
                !string.Equals(male.Identity.SpeciesCode, policy.SpeciesCode, StringComparison.Ordinal))
                return Reject("species_mismatch", "Both animals must match the selected species policy.");
            if (!string.Equals(female.Identity.FarmId, male.Identity.FarmId, StringComparison.Ordinal))
                return Reject("different_farms", "Breeding parents must belong to the same farm.");
            if (female.LifecycleStatus != AnimalLifecycleStatus.Alive || male.LifecycleStatus != AnimalLifecycleStatus.Alive)
                return Reject("not_alive", "Both animals must be alive.");
            if (female.IsPregnant)
                return Reject("female_pregnant", "Female is already pregnant.");
            if (currentTime < female.NextEligibleTime || currentTime < male.NextEligibleTime)
                return Reject("breeding_cooldown", "At least one animal is still in its breeding recovery period.");
            if (female.HealthScore < policy.MinimumHealthScore || male.HealthScore < policy.MinimumHealthScore)
                return Reject("health_below_threshold", "Both animals must meet the species health threshold.");

            if (!female.Identity.BirthTimeKnown || !male.Identity.BirthTimeKnown)
                return Reject("birth_time_unknown", "Both animals need verified birth times before age-based breeding eligibility can be assessed.");
            if (!female.Identity.TryGetAgeHours(currentTime, out long femaleAge) ||
                !male.Identity.TryGetAgeHours(currentTime, out long maleAge))
                return Reject("current_time_before_birth", "Current simulation time cannot precede either parent's birth time.");
            if (femaleAge < policy.MinimumFemaleAgeHours || femaleAge > policy.MaximumFemaleAgeHours)
                return Reject("female_age_outside_range", "Female age is outside the configured breeding range.");
            if (maleAge < policy.MinimumMaleAgeHours || maleAge > policy.MaximumMaleAgeHours)
                return Reject("male_age_outside_range", "Male age is outside the configured breeding range.");

            double relationship = pedigree.GetRelationshipCoefficient(female.Identity.Id, male.Identity.Id);
            if (relationship > policy.MaximumRelationshipCoefficient)
                return new BreedingPairAssessment(false, "kinship_too_high",
                    "Pedigree relationship exceeds the species policy limit.", relationship);

            return new BreedingPairAssessment(true, "eligible", "Pair passes configured breeding checks.", relationship);
        }

        private static BreedingPairAssessment Reject(string code, string explanation)
        {
            return new BreedingPairAssessment(false, code, explanation, 0.0);
        }
    }
}
