using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SpeciesRationEvaluatorTests
    {
        private static SpeciesNutrientRequirementProfile Profile(string status = "approved",
            string species = "cattle", string breed = "Bali", string animalClass = "adult",
            string stage = "maintenance")
        {
            var requirements = new NutrientRequirements("synthetic-test", 0.5, 3, 1, 1, 1, 1, 1);
            return new SpeciesNutrientRequirementProfile(species, breed, animalClass, stage,
                requirements, "Synthetic test only", "https://example.org/test",
                "Test publisher", "Synthetic test population; not biological data",
                BiologicalEvidenceGrade.Preliminary, status);
        }

        [Fact]
        public void EvaluatesRationWhenApprovedProfileMatchesEveryScope()
        {
            var feed = new FeedIngredient("test-feed", 1, 2, 10, 10, 1, 1, 1m);
            var result = new SpeciesRationEvaluator().Evaluate("cattle", "Bali", "adult",
                "maintenance", new[] { new RationLine(feed, 1) }, Profile());

            Assert.True(result.MeetsRequirements);
        }

        [Fact]
        public void RejectsResearchProfileEvenWhenAllScopesMatch()
        {
            var feed = new FeedIngredient("test-feed", 1, 2, 10, 10, 1, 1, 1m);
            Assert.Throws<InvalidOperationException>(() =>
                new SpeciesRationEvaluator().Evaluate("cattle", "Bali", "adult",
                    "maintenance", new[] { new RationLine(feed, 1) }, Profile("research")));
        }

        [Fact]
        public void RejectsWrongSpeciesBreedClassOrProductionStage()
        {
            var evaluator = new SpeciesRationEvaluator();
            var feed = new FeedIngredient("test-feed", 1, 2, 10, 10, 1, 1, 1m);
            var ration = new[] { new RationLine(feed, 1) };

            Assert.Throws<ArgumentException>(() => evaluator.Evaluate("goat", "Bali", "adult",
                "maintenance", ration, Profile()));
            Assert.Throws<ArgumentException>(() => evaluator.Evaluate("cattle", "Holstein", "adult",
                "maintenance", ration, Profile()));
            Assert.Throws<ArgumentException>(() => evaluator.Evaluate("cattle", "Bali", "calf",
                "maintenance", ration, Profile()));
            Assert.Throws<ArgumentException>(() => evaluator.Evaluate("cattle", "Bali", "adult",
                "lactation", ration, Profile()));
        }

        [Fact]
        public void AllowsExplicitAllBreedScope()
        {
            var profile = Profile(breed: "all");
            var feed = new FeedIngredient("test-feed", 1, 2, 10, 10, 1, 1, 1m);
            var result = new SpeciesRationEvaluator().Evaluate("cattle", "Bali", "adult",
                "maintenance", new[] { new RationLine(feed, 1) }, profile);

            Assert.True(result.MeetsRequirements);
        }
    }
}
