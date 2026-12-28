using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// In-memory index of reviewed nutrient requirement profiles. Only explicitly approved,
    /// scope-matching profiles can be resolved for gameplay; this catalog supplies no defaults.
    /// </summary>
    public sealed class SpeciesNutrientRequirementProfileCatalog
    {
        private readonly List<SpeciesNutrientRequirementProfile> _profiles =
            new List<SpeciesNutrientRequirementProfile>();

        public IReadOnlyList<SpeciesNutrientRequirementProfile> Profiles =>
            _profiles.AsReadOnly();

        public void Add(SpeciesNutrientRequirementProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));

            if (_profiles.Any(existing =>
                Same(existing.SpeciesCode, profile.SpeciesCode) &&
                Same(existing.BreedScope, profile.BreedScope) &&
                Same(existing.AnimalClass, profile.AnimalClass) &&
                Same(existing.ProductionStage, profile.ProductionStage)))
                throw new InvalidOperationException("Nutrient requirement profile scope already exists.");

            _profiles.Add(profile);
        }

        /// <summary>
        /// Resolves an approved exact-breed profile first, then an approved "all" breed profile.
        /// Research-only profiles never shadow an approved fallback.
        /// </summary>
        public bool TryFindApproved(string speciesCode, string breed, string animalClass,
            string productionStage, out SpeciesNutrientRequirementProfile profile)
        {
            Require(speciesCode, nameof(speciesCode));
            Require(breed, nameof(breed));
            Require(animalClass, nameof(animalClass));
            Require(productionStage, nameof(productionStage));

            profile = _profiles.FirstOrDefault(candidate =>
                candidate.IsApprovedForGameplay &&
                Same(candidate.SpeciesCode, speciesCode) &&
                Same(candidate.BreedScope, breed) &&
                Same(candidate.AnimalClass, animalClass) &&
                Same(candidate.ProductionStage, productionStage));

            if (profile != null) return true;

            profile = _profiles.FirstOrDefault(candidate =>
                candidate.IsApprovedForGameplay &&
                Same(candidate.SpeciesCode, speciesCode) &&
                Same(candidate.BreedScope, "all") &&
                Same(candidate.AnimalClass, animalClass) &&
                Same(candidate.ProductionStage, productionStage));

            return profile != null;
        }

        private static bool Same(string left, string right) =>
            string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

        private static void Require(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("A non-empty profile lookup scope is required.", name);
        }
    }
}