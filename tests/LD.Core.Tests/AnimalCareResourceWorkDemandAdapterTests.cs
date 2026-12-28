using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalCareResourceWorkDemandAdapterTests
    {
        private static AnimalCareResourceTask CreateWaterTask(string species)
        {
            var waterProfile = new WaterRequirementProfile(species, "reference-population",
                "adult", "maintenance", 1, "Synthetic water fixture",
                "https://example.org/water", "Test publisher",
                "Synthetic test only; not husbandry guidance",
                BiologicalEvidenceGrade.GovernmentOrUniversity, "approved");
            var water = new WaterProvisionAssessmentEngine().Assess(species,
                "reference-population", "adult", "maintenance", 5, 0, waterProfile);
            var environmentProfile = new EnvironmentalRangeProfile(species,
                "reference-population", "adult", "maintenance", 10, 30, 30, 70,
                "Synthetic environment fixture", "https://example.org/environment",
                "Test publisher", "Synthetic test only; not husbandry guidance",
                BiologicalEvidenceGrade.GovernmentOrUniversity, "approved");
            var environment = new EnvironmentalRangeAssessmentEngine().Assess(species,
                "reference-population", "adult", "maintenance", 20, 50, environmentProfile);
            var signals = new AnimalCareResourceSignalEngine().Combine(water, environment);
            return Assert.Single(new AnimalCareResourceTaskPlanner().BuildTasks(signals));
        }

        [Theory]
        [InlineData("cattle")]
        [InlineData("chicken")]
        [InlineData("goat")]
        [InlineData("sheep")]
        [InlineData("pig")]
        [InlineData("duck")]
        [InlineData("horse")]
        public void MapsCareTaskToSpeciesScopedStaffDemand(string species)
        {
            var task = CreateWaterTask(species);
            var demand = AnimalCareResourceWorkDemandAdapter.CreateDemand(
                "water-round-01", task, 12.5, 4);

            Assert.Equal("water-round-01", demand.WorkItemId);
            Assert.Equal("water_provision", demand.TaskCode);
            Assert.Equal(species, demand.SpeciesCode);
            Assert.Equal(12.5, demand.RequestedWorkUnits);
            Assert.Equal(4, demand.BaseWorkUnitsPerHour);
        }

        [Fact]
        public void KeepsDemandUnitsAsExplicitOperationalInputs()
        {
            var task = CreateWaterTask("goat");
            var demand = AnimalCareResourceWorkDemandAdapter.CreateDemand(
                "water-round-02", task, 100, 0.5);

            var plan = DailyStaffWorkloadPlanner.Plan(
                new[] { demand },
                new[] { new DailyStaffCapacity("assignment-1", "staff-1",
                    "water_provision", 50, 2, "goat") });

            var item = Assert.Single(plan);
            Assert.True(item.AllocatedWorkUnits > 0);
            Assert.True(item.UnallocatedWorkUnits > 0);
            Assert.True(item.AllocatedWorkUnits <= 100);
        }

        [Fact]
        public void RejectsNullTaskAndInvalidCallerDemand()
        {
            Assert.Throws<ArgumentNullException>(() =>
                AnimalCareResourceWorkDemandAdapter.CreateDemand("work", null, 1, 1));
            var task = CreateWaterTask("horse");
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                AnimalCareResourceWorkDemandAdapter.CreateDemand("work", task, 1, 0));
        }
    }
}
