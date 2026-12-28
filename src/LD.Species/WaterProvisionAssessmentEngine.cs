using System;
using LivestockDynasty.Species;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Compares clean daily water provision with an explicitly approved, population-scoped
    /// requirement. Environmental adjustments are intentionally not guessed here.
    /// </summary>
    public sealed class WaterProvisionAssessmentEngine
    {
        public WaterProvisionAssessment Assess(string speciesCode, string breed,
            string animalClass, string productionStage, int animalCount,
            double availableCleanLitresPerDay, WaterRequirementProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            Require(speciesCode, nameof(speciesCode));
            Require(breed, nameof(breed));
            Require(animalClass, nameof(animalClass));
            Require(productionStage, nameof(productionStage));
            if (animalCount <= 0) throw new ArgumentOutOfRangeException(nameof(animalCount));
            if (double.IsNaN(availableCleanLitresPerDay) ||
                double.IsInfinity(availableCleanLitresPerDay) || availableCleanLitresPerDay < 0)
                throw new ArgumentOutOfRangeException(nameof(availableCleanLitresPerDay));
            if (!profile.IsApprovedForGameplay)
                throw new InvalidOperationException("Water requirement profile is not approved for gameplay.");
            if (!string.Equals(profile.SpeciesCode, speciesCode.Trim(), StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(profile.BreedScope, breed.Trim(), StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(profile.AnimalClass, animalClass.Trim(), StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(profile.ProductionStage, productionStage.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Water requirement profile does not match species, breed, class, and stage.", nameof(profile));

            double required = profile.LitresPerHeadPerDay * animalCount;
            if (double.IsNaN(required) || double.IsInfinity(required))
                throw new ArgumentOutOfRangeException(nameof(animalCount), "Combined daily water requirement must be finite.");

            return new WaterProvisionAssessment(profile.SpeciesCode, profile.BreedScope,
                profile.AnimalClass, profile.ProductionStage, animalCount,
                required, availableCleanLitresPerDay, profile.LitresPerHeadPerDay);
        }

        private static void Require(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Assessment scope is required.", name);
        }
    }
}