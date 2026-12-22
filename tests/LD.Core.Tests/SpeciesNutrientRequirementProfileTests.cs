using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SpeciesNutrientRequirementProfileTests
    {
        private static NutrientRequirements ExampleRequirements()
        {
            // Synthetic values for contract tests only; these are not gameplay nutrition recommendations.
            return new NutrientRequirements("test-only", 1, 2, 3, 4, 5, 6, 7);
        }

        [Fact]
        public void ProfilePreservesSpeciesStageEvidenceAndRequirementIdentity()
        {
            var requirements = ExampleRequirements();
            var profile = new SpeciesNutrientRequirementProfile("CHICKEN", "Ross 308",
                "broiler", "grower", requirements, "Test reference",
                "https://example.org/test-reference", "Test publisher",
                "Synthetic test population; not biological data",
                BiologicalEvidenceGrade.Preliminary, "research");

            Assert.Equal("chicken", profile.SpeciesCode);
            Assert.Equal("Ross 308", profile.BreedScope);
            Assert.Equal("broiler", profile.AnimalClass);
            Assert.Equal("grower", profile.ProductionStage);
            Assert.Same(requirements, profile.Requirements);
            Assert.Equal("research", profile.ReviewStatus);
            Assert.False(profile.IsApprovedForGameplay);
        }

        [Fact]
        public void OnlyExplicitlyApprovedProfilesAreGameplayApproved()
        {
            var profile = new SpeciesNutrientRequirementProfile("pig", "commercial genetics",
                "grower-finisher", "finisher", ExampleRequirements(), "Reviewed reference",
                "https://example.org/reviewed", "University",
                "Defined commercial population", BiologicalEvidenceGrade.GovernmentOrUniversity,
                "approved");

            Assert.True(profile.IsApprovedForGameplay);
        }

        [Fact]
        public void RejectsSpeciesOutsidePlayableScope()
        {
            Assert.Throws<ArgumentException>(() => new SpeciesNutrientRequirementProfile(
                "fish", "unknown", "adult", "maintenance", ExampleRequirements(),
                "Reference", "https://example.org/ref", "Publisher", "Population",
                BiologicalEvidenceGrade.Preliminary, "research"));
        }

        [Fact]
        public void RejectsMissingProvenanceAndInvalidSourceUri()
        {
            Assert.Throws<ArgumentException>(() => new SpeciesNutrientRequirementProfile(
                "cattle", "all", "adult", "maintenance", ExampleRequirements(),
                "Reference", "not-a-uri", "Publisher", "Population",
                BiologicalEvidenceGrade.Preliminary, "blocked-by-evidence"));
        }

        [Fact]
        public void RejectsNullRequirements()
        {
            Assert.Throws<ArgumentNullException>(() => new SpeciesNutrientRequirementProfile(
                "goat", "Kacang", "kid", "weaning", null, "Reference",
                "https://example.org/ref", "Publisher", "Population",
                BiologicalEvidenceGrade.PeerReviewed, "research"));
        }
    }
}