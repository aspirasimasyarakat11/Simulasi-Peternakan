using System;
using System.Linq;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalCareResourceTaskPlannerTests
    {
        private static AnimalCareResourceSignals Signals(string species,
            double availableWater = 20, double temperature = 20, double humidity = 50)
        {
            var waterProfile = new WaterRequirementProfile(species, "reference-population",
                "adult", "maintenance", 1, "Synthetic test fixture",
                "https://example.org/water", "Test publisher",
                "Synthetic unit-test population; not a husbandry recommendation",
                LivestockDynasty.Core.BiologicalEvidenceGrade.GovernmentOrUniversity, "approved");
            var water = new WaterProvisionAssessmentEngine().Assess(species,
                "reference-population", "adult", "maintenance", 10, availableWater, waterProfile);

            var environmentProfile = new EnvironmentalRangeProfile(species,
                "reference-population", "adult", "maintenance", 10, 30, 30, 70,
                "Synthetic test fixture", "https://example.org/environment", "Test publisher",
                "Synthetic unit-test population; not a husbandry recommendation",
                LivestockDynasty.Core.BiologicalEvidenceGrade.GovernmentOrUniversity, "approved");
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
        public void CreatesNoTasksWhenAllRecordedSignalsAreClear(string species)
        {
            var tasks = new AnimalCareResourceTaskPlanner().CreateTasks(
                Signals(species), "assessment-" + species);

            Assert.Empty(tasks);
        }

        [Fact]
        public void CreatesIndependentTasksAndCarriesWaterShortfall()
        {
            var tasks = new AnimalCareResourceTaskPlanner().CreateTasks(
                Signals("cattle", availableWater: 5, temperature: 35, humidity: 80),
                "assessment-cattle");

            Assert.Equal(3, tasks.Count);
            Assert.Equal(new[]
            {
                "replenish_clean_water",
                "inspect_temperature_reading",
                "inspect_humidity_reading"
            }, tasks.Select(x => x.ActionCode).ToArray());
            Assert.Equal(5, tasks[0].QuantityLitresPerDay);
            Assert.Equal(0, tasks[1].QuantityLitresPerDay);
            Assert.All(tasks, task =>
            {
                Assert.Equal("cattle", task.SpeciesCode);
                Assert.Equal("reference-population", task.Breed);
                Assert.Equal(10, task.AnimalCount);
                Assert.True(task.RequiresHumanReview);
                Assert.Equal("assessment-cattle", task.SourceAssessmentReference);
            });
        }

        [Fact]
        public void CreatesOnlyTheTaskForTheObservedSignal()
        {
            var tasks = new AnimalCareResourceTaskPlanner().CreateTasks(
                Signals("goat", temperature: 35), "assessment-goat");

            var task = Assert.Single(tasks);
            Assert.Equal("inspect_temperature_reading", task.ActionCode);
        }

        [Fact]
        public void RejectsMissingSignalsAndMissingProvenance()
        {
            var planner = new AnimalCareResourceTaskPlanner();
            Assert.Throws<ArgumentNullException>(() => planner.CreateTasks(null, "source"));
            Assert.Throws<ArgumentException>(() => planner.CreateTasks(Signals("pig"), " "));
        }
    }
}
