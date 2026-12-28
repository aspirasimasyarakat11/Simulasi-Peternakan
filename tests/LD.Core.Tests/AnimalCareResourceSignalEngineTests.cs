using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalCareResourceSignalEngineTests
    {
        private static WaterProvisionAssessment Water(string species, double available = 20,
            string breed = "reference-population", string animalClass = "adult",
            string stage = "maintenance")
        {
            var profile = new WaterRequirementProfile(species, breed, animalClass, stage, 1,
                "Synthetic water fixture", "https://example.org/water", "Test publisher",
                "Synthetic unit-test population; not a husbandry recommendation",
                BiologicalEvidenceGrade.GovernmentOrUniversity, "approved");
            return new WaterProvisionAssessmentEngine().Assess(species, breed, animalClass,
                stage, 10, available, profile);
        }

        private static EnvironmentalRangeAssessment Environment(string species, double temp = 20,
            double humidity = 50, string breed = "reference-population",
            string animalClass = "adult", string stage = "maintenance")
        {
            var profile = new EnvironmentalRangeProfile(species, breed, animalClass, stage,
                10, 30, 30, 70, "Synthetic environment fixture",
                "https://example.org/environment", "Test publisher",
                "Synthetic unit-test population; not a husbandry recommendation",
                BiologicalEvidenceGrade.GovernmentOrUniversity, "approved");
            return new EnvironmentalRangeAssessmentEngine().Assess(species, breed,
                animalClass, stage, temp, humidity, profile);
        }

        [Theory]
        [InlineData("cattle")]
        [InlineData("chicken")]
        [InlineData("goat")]
        [InlineData("sheep")]
        [InlineData("pig")]
        [InlineData("duck")]
        [InlineData("horse")]
        public void CombinesMatchingAssessmentsForAllSevenSpecies(string species)
        {
            var result = new AnimalCareResourceSignalEngine().Combine(
                Water(species), Environment(species));

            Assert.Equal(species, result.SpeciesCode);
            Assert.Equal(10, result.AnimalCount);
            Assert.False(result.HasCleanWaterShortfall);
            Assert.False(result.TemperatureOutsideReferenceRange);
            Assert.False(result.HumidityOutsideReferenceRange);
            Assert.False(result.HasAnyRecordedResourceOrEnvironmentSignal);
        }

        [Fact]
        public void ExposesEachOperationalSignalIndependently()
        {
            var engine = new AnimalCareResourceSignalEngine();
            var waterShort = engine.Combine(Water("cattle", available: 5),
                Environment("cattle"));
            var hot = engine.Combine(Water("cattle"), Environment("cattle", temp: 35));
            var humid = engine.Combine(Water("cattle"), Environment("cattle", humidity: 80));
            var all = engine.Combine(Water("cattle", available: 5),
                Environment("cattle", temp: 35, humidity: 80));

            Assert.True(waterShort.HasCleanWaterShortfall);
            Assert.Equal(5, waterShort.CleanWaterShortfallLitresPerDay);
            Assert.True(waterShort.HasAnyRecordedResourceOrEnvironmentSignal);
            Assert.True(hot.TemperatureOutsideReferenceRange);
            Assert.False(hot.HumidityOutsideReferenceRange);
            Assert.True(humid.HumidityOutsideReferenceRange);
            Assert.False(humid.TemperatureOutsideReferenceRange);
            Assert.True(all.HasAnyRecordedResourceOrEnvironmentSignal);
        }

        [Fact]
        public void RejectsMismatchedSpeciesBreedClassAndStage()
        {
            var engine = new AnimalCareResourceSignalEngine();
            Assert.Throws<ArgumentException>(() => engine.Combine(Water("cattle"), Environment("goat")));
            Assert.Throws<ArgumentException>(() => engine.Combine(Water("cattle"),
                Environment("cattle", breed: "another-population")));
            Assert.Throws<ArgumentException>(() => engine.Combine(Water("cattle"),
                Environment("cattle", animalClass: "young")));
            Assert.Throws<ArgumentException>(() => engine.Combine(Water("cattle"),
                Environment("cattle", stage: "lactation")));
        }

        [Fact]
        public void RejectsMissingAssessments()
        {
            var engine = new AnimalCareResourceSignalEngine();
            Assert.Throws<ArgumentNullException>(() => engine.Combine(null, Environment("cattle")));
            Assert.Throws<ArgumentNullException>(() => engine.Combine(Water("cattle"), null));
        }
    }
}
