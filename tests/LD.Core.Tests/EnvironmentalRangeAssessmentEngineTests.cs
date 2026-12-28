using System;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class EnvironmentalRangeAssessmentEngineTests
    {
        private static EnvironmentalRangeProfile Profile(string species,
            string breed = "reference-population", string animalClass = "adult",
            string stage = "maintenance", double minTemp = 10, double maxTemp = 30,
            double minHumidity = 30, double maxHumidity = 70, string status = "approved")
        {
            return new EnvironmentalRangeProfile(species, breed, animalClass, stage,
                minTemp, maxTemp, minHumidity, maxHumidity,
                "Reviewed environmental reference (test fixture)", "https://example.org/environment",
                "Test publisher", "Synthetic unit-test population; not a husbandry recommendation",
                BiologicalEvidenceGrade.GovernmentOrUniversity, status);
        }

        [Theory]
        [InlineData("cattle")]
        [InlineData("chicken")]
        [InlineData("goat")]
        [InlineData("sheep")]
        [InlineData("pig")]
        [InlineData("duck")]
        [InlineData("horse")]
        public void AssessesExplicitPopulationScopeForAllSevenPlayableSpecies(string species)
        {
            var result = new EnvironmentalRangeAssessmentEngine().Assess(species,
                "reference-population", "adult", "maintenance", 20, 50, Profile(species));

            Assert.True(result.TemperatureWithinReferenceRange);
            Assert.True(result.RelativeHumidityWithinReferenceRange);
            Assert.True(result.BothWithinReferenceRanges);
        }

        [Fact]
        public void ReportsTemperatureAndHumidityOutOfBandIndependently()
        {
            var engine = new EnvironmentalRangeAssessmentEngine();
            var profile = Profile("cattle");
            var hot = engine.Assess("cattle", "reference-population", "adult",
                "maintenance", 31, 50, profile);
            var humid = engine.Assess("cattle", "reference-population", "adult",
                "maintenance", 20, 75, profile);
            var both = engine.Assess("cattle", "reference-population", "adult",
                "maintenance", 5, 90, profile);

            Assert.False(hot.TemperatureWithinReferenceRange);
            Assert.True(hot.RelativeHumidityWithinReferenceRange);
            Assert.True(humid.TemperatureWithinReferenceRange);
            Assert.False(humid.RelativeHumidityWithinReferenceRange);
            Assert.False(both.BothWithinReferenceRanges);
        }

        [Fact]
        public void AcceptsInclusiveBoundaryValues()
        {
            var result = new EnvironmentalRangeAssessmentEngine().Assess("horse",
                "reference-population", "adult", "maintenance", 10, 70, Profile("horse"));
            Assert.True(result.BothWithinReferenceRanges);
        }

        [Fact]
        public void RejectsUnapprovedOrMismatchedPopulationProfiles()
        {
            var engine = new EnvironmentalRangeAssessmentEngine();
            Assert.Throws<InvalidOperationException>(() => engine.Assess("cattle",
                "reference-population", "adult", "maintenance", 20, 50, Profile("cattle", status: "research")));
            Assert.Throws<ArgumentException>(() => engine.Assess("goat",
                "reference-population", "adult", "maintenance", 20, 50, Profile("cattle")));
            Assert.Throws<ArgumentException>(() => engine.Assess("cattle",
                "other-breed", "adult", "maintenance", 20, 50, Profile("cattle")));
            Assert.Throws<ArgumentException>(() => engine.Assess("cattle",
                "reference-population", "adult", "lactation", 20, 50, Profile("cattle")));
        }

        [Fact]
        public void RejectsInvalidBoundsAndObservations()
        {
            Assert.Throws<ArgumentException>(() => Profile("cattle", minTemp: 31, maxTemp: 30));
            Assert.Throws<ArgumentOutOfRangeException>(() => Profile("cattle", minHumidity: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Profile("cattle", maxHumidity: 101));
            var engine = new EnvironmentalRangeAssessmentEngine();
            var profile = Profile("cattle");
            Assert.Throws<ArgumentOutOfRangeException>(() => engine.Assess("cattle",
                "reference-population", "adult", "maintenance", double.NaN, 50, profile));
            Assert.Throws<ArgumentOutOfRangeException>(() => engine.Assess("cattle",
                "reference-population", "adult", "maintenance", 20, 101, profile));
        }
    }
}
