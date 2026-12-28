using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class FeedRationPlanAssessmentEngineTests
    {
        private static SpeciesNutrientRequirementProfile Profile(string stage = "maintenance")
        {
            return new SpeciesNutrientRequirementProfile("cattle", "Bali", "adult", stage,
                new NutrientRequirements("approved-cattle-maintenance", 1, 3, 2, 10, 10, 1, 1),
                "Reviewed test profile", "https://example.org/profile", "Test publisher",
                "Test population only", BiologicalEvidenceGrade.GovernmentOrUniversity, "approved");
        }

        private static FeedIngredient Ingredient(string id, decimal cost = 2m)
            => new FeedIngredient(id, 1, 2, 10, 10, 1, 1, cost);

        [Fact]
        public void CatalogBackedAssessmentUsesApprovedExactBreedProfile()
        {
            var catalog = new SpeciesNutrientRequirementProfileCatalog();
            catalog.Add(new SpeciesNutrientRequirementProfile("cattle", "all", "adult", "maintenance",
                Profile().Requirements, "Generic test", "https://example.org/generic", "Test publisher",
                "Test population", BiologicalEvidenceGrade.Preliminary, "approved"));
            var exact = Profile();
            catalog.Add(exact);
            var inventory = new FeedInventory();
            inventory.Receive("hay", 5);

            var plan = new FeedRationPlanAssessmentEngine().Assess("cattle", "Bali", "adult",
                "maintenance", new[] { new RationLine(Ingredient("hay"), 2) }, catalog, inventory, "IDR");

            Assert.Equal("cattle", plan.SpeciesCode);
            Assert.True(plan.IsExecutable);
            Assert.Equal(5, inventory.GetAvailable("hay"), 6);
        }

        [Fact]
        public void CatalogBackedAssessmentRejectsMissingOrUnapprovedProfileWithoutStockMutation()
        {
            var catalog = new SpeciesNutrientRequirementProfileCatalog();
            catalog.Add(new SpeciesNutrientRequirementProfile("cattle", "Bali", "adult", "maintenance",
                Profile().Requirements, "Research only", "https://example.org/research", "Test publisher",
                "Test population", BiologicalEvidenceGrade.Preliminary, "research"));
            var inventory = new FeedInventory();
            inventory.Receive("hay", 5);
            var ration = new[] { new RationLine(Ingredient("hay"), 2) };

            Assert.Throws<InvalidOperationException>(() => new FeedRationPlanAssessmentEngine().Assess(
                "cattle", "Bali", "adult", "maintenance", ration, catalog, inventory, "IDR"));
            Assert.Throws<InvalidOperationException>(() => new FeedRationPlanAssessmentEngine().Assess(
                "goat", "Kacang", "adult", "maintenance", ration, catalog, inventory, "IDR"));
            Assert.Equal(5, inventory.GetAvailable("hay"), 6);
        }

        [Fact]
        public void CatalogBackedAssessmentUsesApprovedAllBreedFallback()
        {
            var catalog = new SpeciesNutrientRequirementProfileCatalog();
            catalog.Add(new SpeciesNutrientRequirementProfile("cattle", "all", "adult", "maintenance",
                Profile().Requirements, "Generic test", "https://example.org/generic", "Test publisher",
                "Test population", BiologicalEvidenceGrade.Preliminary, "approved"));
            var inventory = new FeedInventory();
            inventory.Receive("hay", 5);

            var plan = new FeedRationPlanAssessmentEngine().Assess("cattle", "Madura", "adult",
                "maintenance", new[] { new RationLine(Ingredient("hay"), 2) }, catalog, inventory, "IDR");

            Assert.True(plan.IsExecutable);
            Assert.Equal(5, inventory.GetAvailable("hay"), 6);
        }

        [Fact]
        public void PlanPreviewsNutrientsCostAndAvailableStockWithoutConsumingInventory()
        {
            var inventory = new FeedInventory();
            inventory.Receive("hay", 5);
            var ration = new[] { new RationLine(Ingredient("hay"), 2) };

            var plan = new FeedRationPlanAssessmentEngine().Assess("cattle", "Bali", "adult",
                "maintenance", ration, Profile(), inventory, "idr");

            Assert.True(plan.IsExecutable);
            Assert.Equal(2, plan.TotalQuantityKgAsFed, 6);
            Assert.Equal(4m, plan.EstimatedCost);
            Assert.Equal("IDR", plan.CurrencyCode);
            Assert.Empty(plan.StockShortfalls);
            Assert.Equal(5, inventory.GetAvailable("hay"), 6);
        }

        [Fact]
        public void ReportsEveryIngredientShortfallWithoutMutatingStock()
        {
            var inventory = new FeedInventory();
            inventory.Receive("hay", 1);
            inventory.Receive("grain", 0.25);
            var ration = new[]
            {
                new RationLine(Ingredient("hay"), 2),
                new RationLine(Ingredient("grain"), 1)
            };

            var plan = new FeedRationPlanAssessmentEngine().Assess("cattle", "Bali", "adult",
                "maintenance", ration, Profile(), inventory, "IDR");

            Assert.False(plan.HasSufficientStock);
            Assert.False(plan.IsExecutable);
            Assert.Equal(2, plan.StockShortfalls.Count);
            Assert.Equal("grain", plan.StockShortfalls[0].IngredientId);
            Assert.Equal(0.75, plan.StockShortfalls[0].MissingKgAsFed, 6);
            Assert.Equal("hay", plan.StockShortfalls[1].IngredientId);
            Assert.Equal(1, plan.StockShortfalls[1].MissingKgAsFed, 6);
            Assert.Equal(1, inventory.GetAvailable("hay"), 6);
            Assert.Equal(0.25, inventory.GetAvailable("grain"), 6);
        }

        [Fact]
        public void RejectsUnapprovedOrMismatchedStageProfiles()
        {
            var inventory = new FeedInventory();
            inventory.Receive("hay", 5);
            var ration = new[] { new RationLine(Ingredient("hay"), 2) };
            var research = new SpeciesNutrientRequirementProfile("cattle", "Bali", "adult",
                "maintenance", Profile().Requirements, "Research only", "https://example.org/research",
                "Test publisher", "Test population", BiologicalEvidenceGrade.GovernmentOrUniversity, "research");

            Assert.Throws<InvalidOperationException>(() => new FeedRationPlanAssessmentEngine().Assess(
                "cattle", "Bali", "adult", "maintenance", ration, research, inventory, "IDR"));
            Assert.Throws<ArgumentException>(() => new FeedRationPlanAssessmentEngine().Assess(
                "cattle", "Bali", "adult", "lactation", ration, Profile(), inventory, "IDR"));
        }

        [Theory]
        [InlineData("cattle")]
        [InlineData("chicken")]
        [InlineData("goat")]
        [InlineData("sheep")]
        [InlineData("pig")]
        [InlineData("duck")]
        [InlineData("horse")]
        public void PlanPreflightAcceptsExplicitApprovedProfileForEveryPlayableSpecies(string speciesCode)
        {
            var profile = new SpeciesNutrientRequirementProfile(speciesCode, "all", "adult",
                "maintenance", new NutrientRequirements("approved-" + speciesCode, 1, 3, 2, 10, 10, 1, 1),
                "Reviewed test profile", "https://example.org/profile", "Test publisher",
                "Test population only", BiologicalEvidenceGrade.GovernmentOrUniversity, "approved");
            var inventory = new FeedInventory();
            inventory.Receive("hay", 5);
            var ration = new[] { new RationLine(Ingredient("hay"), 2) };

            var plan = new FeedRationPlanAssessmentEngine().Assess(speciesCode, "Bali", "adult",
                "maintenance", ration, profile, inventory, "IDR");

            Assert.Equal(speciesCode, plan.SpeciesCode);
            Assert.True(plan.IsExecutable);
            Assert.Equal(5, inventory.GetAvailable("hay"), 6);
        }

        [Fact]
        public void RejectsEmptyRationAndInvalidCurrency()
        {
            var inventory = new FeedInventory();
            Assert.Throws<ArgumentException>(() => new FeedRationPlanAssessmentEngine().Assess(
                "cattle", "Bali", "adult", "maintenance", Array.Empty<RationLine>(),
                Profile(), inventory, "IDR"));
            Assert.Throws<ArgumentException>(() => new FeedRationPlanAssessmentEngine().Assess(
                "cattle", "Bali", "adult", "maintenance",
                new[] { new RationLine(Ingredient("hay"), 1) }, Profile(), inventory, "ID1"));
        }
    }
}