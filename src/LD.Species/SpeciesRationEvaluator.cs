using System;
using System.Collections.Generic;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Species-layer entry point for ration evaluation. It prevents research or mismatched
    /// nutrient profiles from being used as gameplay requirements.
    /// </summary>
    public sealed class SpeciesRationEvaluator
    {
        private readonly RationEvaluator _evaluator;

        public SpeciesRationEvaluator()
            : this(new RationEvaluator())
        {
        }

        public SpeciesRationEvaluator(RationEvaluator evaluator)
        {
            _evaluator = evaluator ?? throw new ArgumentNullException(nameof(evaluator));
        }

        public RationEvaluation Evaluate(string speciesCode, string breed, string animalClass,
            string productionStage, IEnumerable<RationLine> ration,
            SpeciesNutrientRequirementProfile profile)
        {
            if (string.IsNullOrWhiteSpace(speciesCode))
                throw new ArgumentException("Species code is required.", nameof(speciesCode));
            if (string.IsNullOrWhiteSpace(breed))
                throw new ArgumentException("Breed is required.", nameof(breed));
            if (string.IsNullOrWhiteSpace(animalClass))
                throw new ArgumentException("Animal class is required.", nameof(animalClass));
            if (string.IsNullOrWhiteSpace(productionStage))
                throw new ArgumentException("Production stage is required.", nameof(productionStage));
            if (ration == null) throw new ArgumentNullException(nameof(ration));
            if (profile == null) throw new ArgumentNullException(nameof(profile));

            if (!profile.IsApprovedForGameplay)
                throw new InvalidOperationException("Nutrient profile is not approved for gameplay.");

            Match(profile.SpeciesCode, speciesCode, "species");
            if (!string.Equals(profile.BreedScope, "all", StringComparison.OrdinalIgnoreCase))
                Match(profile.BreedScope, breed, "breed");
            Match(profile.AnimalClass, animalClass, "animal class");
            Match(profile.ProductionStage, productionStage, "production stage");

            return _evaluator.Evaluate(ration, profile.Requirements);
        }

        private static void Match(string expected, string actual, string scope)
        {
            if (!string.Equals(expected, actual.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Nutrient profile does not match the requested " + scope + ".");
        }
    }
}
