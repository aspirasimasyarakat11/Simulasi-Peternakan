using System;
using System.Collections.Generic;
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
        private readonly SpeciesRationEvaluator _rationEvaluator;
        private readonly AnimalFeedConversionAssessmentEngine _feedConversionEngine =
            new AnimalFeedConversionAssessmentEngine();

        public AnimalDevelopmentAssessmentEngine()
            : this(new SpeciesRationEvaluator())
        {
        }

        public AnimalDevelopmentAssessmentEngine(SpeciesRationEvaluator rationEvaluator)
        {
            _rationEvaluator = rationEvaluator ?? throw new ArgumentNullException(nameof(rationEvaluator));
        }

        public AnimalDevelopmentAssessment Assess(AnimalIdentity identity,
            AnimalConditionSnapshot currentCondition,
            AnimalConditionSnapshot previousCondition = null,
            AgeBandGrowthReference ageBandReference = null,
            SourcedGompertzGrowthReference gompertzReference = null,
            GeneticEvaluation geneticMerit = null,
            SpeciesNutrientRequirementProfile nutritionProfile = null,
            IEnumerable<RationLine> plannedRation = null,
            IEnumerable<FeedConsumptionRecord> actualFeedEvents = null,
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

            var rationEvaluation = EvaluatePlannedRation(identity, nutritionProfile,
                plannedRation, animalClass, productionStage);
            var feedConversion = EvaluateActualFeedConversion(identity, previousCondition,
                currentCondition, actualFeedEvents);

            return new AnimalDevelopmentAssessment(identity, currentCondition.ObservedAt,
                trend, ageBandComparison, gompertzComparison, geneticMerit,
                rationEvaluation, feedConversion, nutritionProfile);
        }

        private AnimalFeedConversionAssessment EvaluateActualFeedConversion(AnimalIdentity identity,
            AnimalConditionSnapshot previousCondition, AnimalConditionSnapshot currentCondition,
            IEnumerable<FeedConsumptionRecord> actualFeedEvents)
        {
            if (actualFeedEvents == null) return null;
            if (previousCondition == null)
                throw new ArgumentException("Previous measured weight is required to assess actual feed conversion.");
            return _feedConversionEngine.Assess(identity,
                new AnimalWeightObservation(identity.Id, previousCondition.ObservedAt, previousCondition.LiveWeightKg),
                new AnimalWeightObservation(identity.Id, currentCondition.ObservedAt, currentCondition.LiveWeightKg),
                actualFeedEvents);
        }

        private RationEvaluation EvaluatePlannedRation(AnimalIdentity identity,
            SpeciesNutrientRequirementProfile profile, IEnumerable<RationLine> ration,
            string animalClass, string productionStage)
        {
            if ((profile == null) != (ration == null))
                throw new ArgumentException("Nutrition profile and planned ration lines must be supplied together.");
            if (profile == null) return null;
            if (string.IsNullOrWhiteSpace(animalClass) || string.IsNullOrWhiteSpace(productionStage))
                throw new ArgumentException("Animal class and production stage are required for ration assessment.");
            return _rationEvaluator.Evaluate(identity.SpeciesCode, identity.BreedId,
                animalClass, productionStage, ration, profile);
        }
    }
}
