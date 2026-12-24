using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Composes independent growth, genetics, and approved ration assessments for one animal.
    /// It does not infer that a ration caused observed growth or that genetic merit is phenotype.
    /// </summary>
    public sealed class AnimalDevelopmentAssessmentEngine
    {
        private readonly AnimalGrowthTrendEngine _trendEngine = new AnimalGrowthTrendEngine();
        private readonly GrowthReferenceComparisonEngine _ageBandEngine = new GrowthReferenceComparisonEngine();
        private readonly GompertzGrowthReferenceComparisonEngine _gompertzEngine =
            new GompertzGrowthReferenceComparisonEngine();

        public AnimalDevelopmentAssessment Assess(AnimalIdentity identity,
            AnimalConditionSnapshot currentCondition,
            AnimalConditionSnapshot previousCondition = null,
            AgeBandGrowthReference ageBandReference = null,
            SourcedGompertzGrowthReference gompertzReference = null,
            GeneticEvaluation geneticMerit = null,
            SpeciesNutrientRequirementProfile nutritionProfile = null,
            RationEvaluation plannedRation = null,
            string animalClass = null,
            string productionStage = null)
        {
            if (identity == null) throw new ArgumentNullException(nameof(identity));
            if (currentCondition == null) throw new ArgumentNullException(nameof(currentCondition));
            if (currentCondition.AnimalId != identity.Id)
                throw new InvalidOperationException("Current condition belongs to another animal.");
            if (ageBandReference != null && gompertzReference != null)
                throw new ArgumentException("Choose one population growth reference per assessment.");

            AnimalGrowthTrend trend = null;
            if (previousCondition != null)
                trend = _trendEngine.Assess(identity, previousCondition, currentCondition);

            GrowthReferenceComparison ageBandComparison = null;
            if (ageBandReference != null)
                _ageBandEngine.TryCompare(identity, currentCondition, ageBandReference, out ageBandComparison);

            GompertzGrowthReferenceComparison gompertzComparison = null;
            if (gompertzReference != null)
                _gompertzEngine.TryCompare(identity, currentCondition, gompertzReference, out gompertzComparison);

            if (geneticMerit != null &&
                (geneticMerit.AnimalId != identity.Id ||
                 !string.Equals(geneticMerit.SpeciesCode, identity.SpeciesCode, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Genetic evaluation must belong to the assessed animal and species.");

            ValidateRationInputs(identity, nutritionProfile, plannedRation, animalClass, productionStage);

            return new AnimalDevelopmentAssessment(identity, currentCondition.ObservedAt,
                trend, ageBandComparison, gompertzComparison, geneticMerit,
                plannedRation, nutritionProfile);
        }

        private static void ValidateRationInputs(AnimalIdentity identity,
            SpeciesNutrientRequirementProfile profile, RationEvaluation ration,
            string animalClass, string productionStage)
        {
            if ((profile == null) != (ration == null))
                throw new ArgumentException("Nutrition profile and planned ration evaluation must be supplied together.");
            if (profile == null) return;
            if (!profile.IsApprovedForGameplay)
                throw new InvalidOperationException("Nutrition profile is not approved for gameplay.");
            if (!string.Equals(profile.SpeciesCode, identity.SpeciesCode, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Nutrition profile species does not match the animal.");
            if (!string.Equals(profile.BreedScope, "all", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(profile.BreedScope, identity.BreedId, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Nutrition profile breed scope does not match the animal.");
            if (string.IsNullOrWhiteSpace(animalClass) ||
                !string.Equals(profile.AnimalClass, animalClass.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Nutrition profile animal class does not match the assessment.");
            if (string.IsNullOrWhiteSpace(productionStage) ||
                !string.Equals(profile.ProductionStage, productionStage.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Nutrition profile production stage does not match the assessment.");
        }
    }
}
