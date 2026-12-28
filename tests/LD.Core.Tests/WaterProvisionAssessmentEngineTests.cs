using System;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class WaterProvisionAssessmentEngineTests
    {
        private static WaterRequirementProfile Profile(string species, string breed = "reference-population",
            string animalClass = "adult", string stage = "maintenance", double litres = 10)
        {
            return new WaterRequirementProfile(species, breed, animalClass, stage, litres,
                "Reviewed water reference (test fixture)", "https://example.org/water",
                "Test publisher", "Synthetic unit-test population; not a husbandry recommendation",
                BiologicalEvidenceGrade.GovernmentOrUniversity, "approved");
        }

        [Theory]
        [InlineData("cattle")]
        [InlineData("chicken")]
        [InlineData("goat")]
        [InlineData("sheep")]
        [InlineData("pig")]
        [InlineData("duck")]
        [InlineData("horse")]
        public void AssessesAllSevenPlayableSpeciesFromExplicitApprovedProfiles(string species)
        {
            var profile = Profile(species);
            var result = new WaterProvisionAssessmentEngine().Assess(species, "reference-population",
                "adult", "maintenance", 5, 50, profile);

            Assert.Equal(species, result.SpeciesCode);
            Assert.Equal(50, result.RequiredLitresPerDay, 6);
            Assert.True(result.HasSufficientCleanWater);
            Assert.Equal(0, result.ShortfallLitresPerDay, 6);
            Assert.Equal(0, result.SurplusLitresPerDay, 6);
        }

        [Fact]
        public void ReportsDailyShortfallAndSurplusWithoutChangingAnyExternalWaterStock()
        {
            var engine = new WaterProvisionAssessmentEngine();
            var profile = Profile("cattle", litres: 12);
            var shortage = engine.Assess("cattle", "reference-population", "adult",
                "maintenance", 4, 30, profile);
            var surplus = engine.Assess("cattle", "reference-population", "adult",
                "maintenance", 4, 60, profile);

            Assert.Equal(48, shortage.RequiredLitresPerDay, 6);
            Assert.Equal(18, shortage.ShortfallLitresPerDay, 6);
            Assert.False(shortage.HasSufficientCleanWater);
            Assert.Equal(12, shortage.RequiredLitresPerHeadPerDay, 6);
            Assert.Equal(12, surplus.SurplusLitresPerDay, 6);
            Assert.Equal(0, surplus.ShortfallLitresPerDay, 6);
        }

        [Fact]
        public void RejectsUnapprovedAndMismatchedProfiles()
        {
            var engine = new WaterProvisionAssessmentEngine();
            var unreviewed = new WaterRequirementProfile("cattle", "reference-population",
                "adult", "maintenance", 10, "Research only", "https://example.org/water",
                "Test publisher", "Test population", BiologicalEvidenceGrade.GovernmentOrUniversity, "research");
            Assert.Throws<InvalidOperationException>(() => engine.Assess("cattle",
                "reference-population", "adult", "maintenance", 2, 20, unreviewed));
            Assert.Throws<ArgumentException>(() => engine.Assess("goat",
                "reference-population", "adult", "maintenance", 2, 20, Profile("cattle")));
            Assert.Throws<ArgumentException>(() => engine.Assess("cattle",
                "different-breed", "adult", "maintenance", 2, 20, Profile("cattle")));
            Assert.Throws<ArgumentException>(() => engine.Assess("cattle",
                "reference-population", "adult", "lactation", 2, 20, Profile("cattle")));
        }

        [Fact]
        public void RejectsInvalidCountsWaterAndProfiles()
        {
            var engine = new WaterProvisionAssessmentEngine();
            var profile = Profile("horse");
            Assert.Throws<ArgumentOutOfRangeException>(() => engine.Assess("horse",
                "reference-population", "adult", "maintenance", 0, 10, profile));
            Assert.Throws<ArgumentOutOfRangeException>(() => engine.Assess("horse",
                "reference-population", "adult", "maintenance", 1, double.NaN, profile));
            Assert.Throws<ArgumentOutOfRangeException>(() => engine.Assess("horse",
                "reference-population", "adult", "maintenance", 1, -1, profile));
            Assert.Throws<ArgumentOutOfRangeException>(() => Profile("horse", litres: 0));
        }
    }
}