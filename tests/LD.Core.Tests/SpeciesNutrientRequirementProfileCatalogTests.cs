using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SpeciesNutrientRequirementProfileCatalogTests
    {
        private static SpeciesNutrientRequirementProfile Profile(string species = "cattle",
            string breed = "all", string animalClass = "adult", string stage = "maintenance",
            string review = "approved")
        {
            // Synthetic values for catalog contract tests only; not biological recommendations.
            return new SpeciesNutrientRequirementProfile(species, breed, animalClass, stage,
                new NutrientRequirements("test-only", 1, 2, 3, 4, 5, 6, 7),
                "Test reference", "https://example.org/test", "Test publisher",
                "Synthetic test population", BiologicalEvidenceGrade.Preliminary, review);
        }

        [Fact]
        public void ResolvesApprovedExactBreedBeforeApprovedAllBreedFallback()
        {
            var catalog = new SpeciesNutrientRequirementProfileCatalog();
            var fallback = Profile();
            var exact = Profile(breed: "Bali");
            catalog.Add(fallback);
            catalog.Add(exact);

            Assert.True(catalog.TryFindApproved("CATTLE", "Bali", "adult", "maintenance", out var found));
            Assert.Same(exact, found);
            Assert.True(catalog.TryFindApproved("cattle", "Madura", "adult", "maintenance", out found));
            Assert.Same(fallback, found);
        }

        [Fact]
        public void ResearchOnlyExactProfileDoesNotShadowApprovedAllBreedFallback()
        {
            var catalog = new SpeciesNutrientRequirementProfileCatalog();
            var fallback = Profile();
            catalog.Add(Profile(breed: "Bali", review: "research"));
            catalog.Add(fallback);

            Assert.True(catalog.TryFindApproved("cattle", "Bali", "adult", "maintenance", out var found));
            Assert.Same(fallback, found);
        }

        [Fact]
        public void DoesNotResolveDifferentSpeciesClassOrProductionStage()
        {
            var catalog = new SpeciesNutrientRequirementProfileCatalog();
            catalog.Add(Profile());

            Assert.False(catalog.TryFindApproved("goat", "all", "adult", "maintenance", out _));
            Assert.False(catalog.TryFindApproved("cattle", "all", "kid", "maintenance", out _));
            Assert.False(catalog.TryFindApproved("cattle", "all", "adult", "lactation", out _));
        }

        [Fact]
        public void RejectsDuplicateProfileScopeRegardlessOfReviewStatus()
        {
            var catalog = new SpeciesNutrientRequirementProfileCatalog();
            catalog.Add(Profile(review: "research"));

            Assert.Throws<InvalidOperationException>(() => catalog.Add(Profile(review: "approved")));
        }

        [Fact]
        public void RejectsBlankLookupScope()
        {
            var catalog = new SpeciesNutrientRequirementProfileCatalog();

            Assert.Throws<ArgumentException>(() =>
                catalog.TryFindApproved("cattle", " ", "adult", "maintenance", out _));
        }

        [Theory]
        [InlineData("cattle")]
        [InlineData("chicken")]
        [InlineData("goat")]
        [InlineData("sheep")]
        [InlineData("pig")]
        [InlineData("duck")]
        [InlineData("horse")]
        public void ResolvesExplicitApprovedProfileForEveryPlayableSpecies(string species)
        {
            var catalog = new SpeciesNutrientRequirementProfileCatalog();
            catalog.Add(Profile(species));

            Assert.True(catalog.TryFindApproved(species, "Bali", "adult", "maintenance", out var found));
            Assert.Equal(species, found.SpeciesCode);
            Assert.True(found.IsApprovedForGameplay);
        }
    }
}