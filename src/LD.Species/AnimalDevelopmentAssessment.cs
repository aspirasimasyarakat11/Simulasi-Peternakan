namespace LivestockDynasty.Species
{
    using LivestockDynasty.Core;

    /// <summary>
    /// Combines independently measured or assessed development dimensions for one animal.
    /// A planned ration is not proof of actual intake; genetic merit is not phenotype;
    /// population growth references are not deterministic individual targets.
    /// </summary>
    public sealed class AnimalDevelopmentAssessment
    {
        public AnimalId AnimalId { get; }
        public string SpeciesCode { get; }
        public string BreedId { get; }
        public SimulationTime AssessedAt { get; }
        public AnimalGrowthTrend ObservedGrowthTrend { get; }
        public GrowthReferenceComparison AgeBandComparison { get; }
        public GompertzGrowthReferenceComparison GompertzComparison { get; }
        public GeneticEvaluation GeneticMerit { get; }
        public RationEvaluation PlannedRation { get; }
        public AnimalFeedConversionAssessment ActualFeedConversion { get; }
        public string NutritionProfileId { get; }
        public string NutritionProfileSourceUri { get; }
        public bool HasObservedGrowthTrend => ObservedGrowthTrend != null;
        public bool HasPopulationGrowthComparison =>
            AgeBandComparison != null || GompertzComparison != null;
        public bool HasGeneticMerit => GeneticMerit != null;
        public bool HasPlannedRationAssessment => PlannedRation != null;
        public bool HasActualFeedConversion => ActualFeedConversion != null;

        internal AnimalDevelopmentAssessment(AnimalIdentity identity, SimulationTime assessedAt,
            AnimalGrowthTrend trend, GrowthReferenceComparison ageBandComparison,
            GompertzGrowthReferenceComparison gompertzComparison,
            GeneticEvaluation geneticMerit, RationEvaluation plannedRation,
            AnimalFeedConversionAssessment actualFeedConversion,
            SpeciesNutrientRequirementProfile nutritionProfile)
        {
            AnimalId = identity.Id;
            SpeciesCode = identity.SpeciesCode;
            BreedId = identity.BreedId;
            AssessedAt = assessedAt;
            ObservedGrowthTrend = trend;
            AgeBandComparison = ageBandComparison;
            GompertzComparison = gompertzComparison;
            GeneticMerit = geneticMerit;
            PlannedRation = plannedRation;
            ActualFeedConversion = actualFeedConversion;
            NutritionProfileId = nutritionProfile?.Requirements.ProfileId;
            NutritionProfileSourceUri = nutritionProfile?.SourceUri;
        }
    }
}
