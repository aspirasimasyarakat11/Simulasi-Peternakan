using System;
using System.Collections.Generic;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalDevelopmentAssessmentEngineTests
    {
        private static SpeciesNutrientRequirementProfile KubGrowerProfile(string status = "approved",
            string species = "chicken", string breed = "kub")
        {
            return new SpeciesNutrientRequirementProfile(species, breed, "grower", "growth",
                new NutrientRequirements("kub-grower-test", 0.5, 3, 1, 1, 1, 1, 1),
                "Synthetic test profile", "https://example.org/kub-test",
                "Test fixture", "Synthetic only; not biological recommendation",
                BiologicalEvidenceGrade.Preliminary, status);
        }

        private static RationLine[] BuildRationLines()
        {
            var feed = new FeedIngredient("test-feed", 1, 2, 10, 10, 1, 1, 1m);
            return new[] { new RationLine(feed, 1) };
        }

        [Fact]
        public void ComposesObservedGrowthPopulationReferenceGeneticsAndApprovedRation()
        {
            var id = AnimalId.NewId();
            var identity = new AnimalIdentity(id, "chicken", "kub", "farm",
                AnimalSex.Male, new SimulationTime(0));
            var previous = new AnimalConditionSnapshot(id, new SimulationTime(30 * 24),
                0.50, 3, 90, 95, 5);
            var current = new AnimalConditionSnapshot(id, new SimulationTime(60 * 24),
                0.70, 3, 92, 95, 4);
            var genotype = new GenotypeProfile(id, "chicken",
                new[] { new LocusGenotype("growth", "A", "a") });
            var rule = new GeneticLocusRule("chicken", "growth", "growth_merit",
                new Dictionary<string, double> { ["A"] = 0.2, ["a"] = 0.1 });
            var genetic = new GeneticEvaluationEngine().Evaluate(genotype, new[] { rule });
            var profile = KubGrowerProfile();
            var rationLines = BuildRationLines();

            var assessment = new AnimalDevelopmentAssessmentEngine().Assess(identity, current,
                previous, KubChickenGrowthReferenceFactory.Create(AnimalSex.Male),
                geneticMerit: genetic, nutritionProfile: profile, plannedRation: rationLines,
                animalClass: "grower", productionStage: "growth");

            Assert.Equal(id, assessment.AnimalId);
            Assert.Equal("chicken", assessment.SpeciesCode);
            Assert.True(assessment.HasObservedGrowthTrend);
            Assert.Equal(0.20, assessment.ObservedGrowthTrend.WeightChangeKg, 6);
            Assert.True(assessment.HasPopulationGrowthComparison);
            Assert.Equal(0.650, assessment.AgeBandComparison.MeanWeightKg, 6);
            Assert.True(assessment.HasGeneticMerit);
            Assert.Equal(0.3, assessment.GeneticMerit.TraitValues["growth_merit"], 6);
            Assert.True(assessment.HasPlannedRationAssessment);
            Assert.True(assessment.PlannedRation.MeetsRequirements);
            Assert.Equal("kub-grower-test", assessment.NutritionProfileId);
            Assert.Equal("https://example.org/kub-test", assessment.NutritionProfileSourceUri);
        }

        [Fact]
        public void RejectsGeneticEvaluationFromAnotherAnimal()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "chicken", "kub", "farm",
                AnimalSex.Male, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(60 * 24),
                0.70, 3, 90, 95, 5);
            var unrelated = new GeneticEvaluation(AnimalId.NewId(), "chicken",
                new Dictionary<string, double> { ["growth"] = 0.2 });

            Assert.Throws<InvalidOperationException>(() =>
                new AnimalDevelopmentAssessmentEngine().Assess(identity, condition,
                    geneticMerit: unrelated));
        }

        [Fact]
        public void RejectsUnapprovedOrMismatchedRationEvidence()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "chicken", "kub", "farm",
                AnimalSex.Male, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(60 * 24),
                0.70, 3, 90, 95, 5);
            var researchProfile = KubGrowerProfile("research");

            Assert.Throws<InvalidOperationException>(() =>
                new AnimalDevelopmentAssessmentEngine().Assess(identity, condition,
                    nutritionProfile: researchProfile,
                    plannedRation: BuildRationLines(),
                    animalClass: "grower", productionStage: "growth"));

            var wrongBreed = KubGrowerProfile(breed: "broiler");
            Assert.Throws<ArgumentException>(() =>
                new AnimalDevelopmentAssessmentEngine().Assess(identity, condition,
                    nutritionProfile: wrongBreed,
                    plannedRation: BuildRationLines(),
                    animalClass: "grower", productionStage: "growth"));
        }

        [Fact]
        public void RequiresRationAndProfileTogetherAndCorrectAnimalClassAndStage()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "chicken", "kub", "farm",
                AnimalSex.Male, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(60 * 24),
                0.70, 3, 90, 95, 5);
            var profile = KubGrowerProfile();
            var rationLines = BuildRationLines();
            var engine = new AnimalDevelopmentAssessmentEngine();

            Assert.Throws<ArgumentException>(() => engine.Assess(identity, condition,
                nutritionProfile: profile));
            Assert.Throws<ArgumentException>(() => engine.Assess(identity, condition,
                nutritionProfile: profile, plannedRation: rationLines,
                animalClass: "adult", productionStage: "growth"));
            Assert.Throws<ArgumentException>(() => engine.Assess(identity, condition,
                nutritionProfile: profile, plannedRation: rationLines,
                animalClass: "grower", productionStage: "maintenance"));
        }

        [Fact]
        public void RejectsTwoPopulationGrowthReferencesInOneAssessment()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "duck", "local-white-muscovy", "farm",
                AnimalSex.Unknown, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(50 * 24),
                1, 3, 90, 95, 5);

            Assert.Throws<ArgumentException>(() =>
                new AnimalDevelopmentAssessmentEngine().Assess(identity, condition,
                    ageBandReference: new AgeBandGrowthReference("duck", "local-white-muscovy",
                        "Unsexed population",
                        new[] { new AgeBandGrowthPoint(50, 50, 0.95) },
                        "Test reference", "https://example.org/growth", "Test publisher",
                        "Synthetic test data", BiologicalEvidenceGrade.Preliminary),
                    gompertzReference: LocalWhiteMuscovyGrowthReferenceFactory.Create()));
        }

        [Fact]
        public void IncludesActualFeedConversionOnlyFromLoggedFeedEvents()
        {
            var id = AnimalId.NewId();
            var identity = new AnimalIdentity(id, "chicken", "kub", "farm",
                AnimalSex.Male, new SimulationTime(0));
            var previous = new AnimalConditionSnapshot(id, new SimulationTime(24),
                0.50, 3, 90, 95, 5);
            var current = new AnimalConditionSnapshot(id, new SimulationTime(48),
                0.60, 3, 90, 95, 5);
            var inventory = new FeedInventory();
            inventory.Receive("test-feed", 2);
            var finances = new FarmFinanceLedger("IDR", 100m, new SimulationTime(0));
            var feed = new FeedIngredient("test-feed", 0.9, 2, 10, 10, 1, 1, 1m);
            var record = new IndividualFeedConsumptionService().RecordFeeding(id.ToString(),
                new SimulationTime(36), new[] { new RationLine(feed, 1) },
                inventory, finances, "development-feed-fcr-001");

            var assessment = new AnimalDevelopmentAssessmentEngine().Assess(identity, current,
                previous, actualFeedEvents: new[] { record });

            Assert.True(assessment.HasActualFeedConversion);
            Assert.Equal(0.10, assessment.ActualFeedConversion.WeightGainKg, 6);
            Assert.Equal(0.9, assessment.ActualFeedConversion.TotalFeedDryMatterKg, 6);
            Assert.Equal(9.0, assessment.ActualFeedConversion.DryMatterFeedConversionRatio.Value, 6);
        }

        [Fact]
        public void RequiresPreviousWeightToAssessActualFeedConversion()
        {
            var id = AnimalId.NewId();
            var identity = new AnimalIdentity(id, "chicken", "kub", "farm",
                AnimalSex.Male, new SimulationTime(0));
            var current = new AnimalConditionSnapshot(id, new SimulationTime(48),
                0.60, 3, 90, 95, 5);
            var inventory = new FeedInventory();
            inventory.Receive("test-feed", 2);
            var finances = new FarmFinanceLedger("IDR", 100m, new SimulationTime(0));
            var feed = new FeedIngredient("test-feed", 0.9, 2, 10, 10, 1, 1, 1m);
            var record = new IndividualFeedConsumptionService().RecordFeeding(id.ToString(),
                new SimulationTime(36), new[] { new RationLine(feed, 1) },
                inventory, finances, "development-feed-fcr-002");

            Assert.Throws<ArgumentException>(() =>
                new AnimalDevelopmentAssessmentEngine().Assess(identity, current,
                    actualFeedEvents: new[] { record }));
        }

        [Fact]
        public void KeepsObservedTrendWhenNoBiologicalReferenceIsAvailable()
        {
            var id = AnimalId.NewId();
            var identity = new AnimalIdentity(id, "sheep", "garut", "farm",
                AnimalSex.Unknown, new SimulationTime(0));
            var previous = new AnimalConditionSnapshot(id, new SimulationTime(24),
                12, 3, 90, 95, 5);
            var current = new AnimalConditionSnapshot(id, new SimulationTime(48),
                12.2, 3, 90, 95, 5);

            var assessment = new AnimalDevelopmentAssessmentEngine().Assess(identity, current, previous);

            Assert.True(assessment.HasObservedGrowthTrend);
            Assert.False(assessment.HasPopulationGrowthComparison);
            Assert.False(assessment.HasGeneticMerit);
            Assert.False(assessment.HasPlannedRationAssessment);
        }
    }
}
