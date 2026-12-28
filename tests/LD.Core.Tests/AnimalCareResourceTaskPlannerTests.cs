using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalCareResourceTaskPlannerTests
    {
        private static AnimalCareResourceSignals Signals(string species, double availableWater,
            double temperature, double humidity)
        {
            var waterProfile = new WaterRequirementProfile(species, "reference-population",
                "adult", "maintenance", 1, "Synthetic water fixture",
                "https://example.org/water", "Test publisher",
                "Synthetic test only; not husbandry guidance",
                BiologicalEvidenceGrade.GovernmentOrUniversity, "approved");
            var water = new WaterProvisionAssessmentEngine().Assess(species,
                "reference-population", "adult", "maintenance", 10, availableWater, waterProfile);

            var environmentProfile = new EnvironmentalRangeProfile(species,
                "reference-population", "adult", "maintenance", 10, 30, 30, 70,
                "Synthetic environment fixture", "https://example.org/environment",
                "Test publisher", "Synthetic test only; not husbandry guidance",
                BiologicalEvidenceGrade.GovernmentOrUniversity, "approved");
            var environment = new EnvironmentalRangeAssessmentEngine().Assess(species,
                "reference-population", "adult", "maintenance", temperature, humidity,
                environmentProfile);
            return new AnimalCareResourceSignalEngine().Combine(water, environment);
        }

        [Theory]
        [InlineData("cattle")]
        [InlineData("chicken")]
        [InlineData("goat")]
        [InlineData("sheep")]
        [InlineData("pig")]
        [InlineData("duck")]
        [InlineData("horse")]
        public void ProducesHerdScopedTasksForAllPlayableSpecies(string species)
        {
            var tasks = new AnimalCareResourceTaskPlanner().BuildTasks(
                Signals(species, 5, 35, 80));

            Assert.Equal(3, tasks.Count);
            Assert.All(tasks, task =>
            {
                Assert.Equal(species, task.SpeciesCode);
                Assert.Equal("reference-population", task.Breed);
                Assert.Equal(10, task.AffectedAnimalCount);
            });
            Assert.Equal("water_provision", tasks[0].TaskCode);
            Assert.Equal(5, tasks[0].CleanWaterShortfallLitresPerDay);
            Assert.Equal("clean_water_shortfall", tasks[0].ReasonCode);
            Assert.Equal("environment_review", tasks[1].TaskCode);
            Assert.Equal("temperature_outside_reference", tasks[1].ReasonCode);
            Assert.Equal("humidity_outside_reference", tasks[2].ReasonCode);
        }

        [Fact]
        public void ProducesNoTasksWhenThereAreNoSignals()
        {
            var tasks = new AnimalCareResourceTaskPlanner().BuildTasks(
                Signals("cattle", 20, 20, 50));
            Assert.Empty(tasks);
        }

        [Fact]
        public void KeepsTemperatureAndHumidityReasonsIndependent()
        {
            var tasks = new AnimalCareResourceTaskPlanner().BuildTasks(
                Signals("horse", 20, 35, 50));
            Assert.Single(tasks);
            Assert.Equal("temperature_outside_reference", tasks[0].ReasonCode);
        }

        [Fact]
        public void RejectsNullSignals()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new AnimalCareResourceTaskPlanner().BuildTasks(null));
        }
    }
}