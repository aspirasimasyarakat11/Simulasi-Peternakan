using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalCareResourceDailyWorkPlannerTests
    {
        private static AnimalCareResourceSignals Signals(string species, double water,
            double temperature, double humidity)
        {
            var waterProfile = new WaterRequirementProfile(species, "reference-population",
                "adult", "maintenance", 1, "Synthetic test", "https://example.org/water",
                "Test publisher", "Synthetic fixture only", BiologicalEvidenceGrade.GovernmentOrUniversity, "approved");
            var waterAssessment = new WaterProvisionAssessmentEngine().Assess(species,
                "reference-population", "adult", "maintenance", 10, water, waterProfile);
            var environmentProfile = new EnvironmentalRangeProfile(species, "reference-population",
                "adult", "maintenance", 10, 30, 30, 70, "Synthetic test",
                "https://example.org/environment", "Test publisher", "Synthetic fixture only",
                BiologicalEvidenceGrade.GovernmentOrUniversity, "approved");
            var environmentAssessment = new EnvironmentalRangeAssessmentEngine().Assess(species,
                "reference-population", "adult", "maintenance", temperature, humidity, environmentProfile);
            return new AnimalCareResourceSignalEngine().Combine(waterAssessment, environmentAssessment);
        }

        [Theory]
        [InlineData("cattle")]
        [InlineData("chicken")]
        [InlineData("goat")]
        [InlineData("sheep")]
        [InlineData("pig")]
        [InlineData("duck")]
        [InlineData("horse")]
        public void BuildsDailyWorkPlanAndKeepsUnspecifiedTasksVisible(string species)
        {
            var plan = new AnimalCareResourceDailyWorkPlanner().Build(
                Signals(species, 5, 35, 80),
                new[] { new AnimalCareWorkDemandInput("clean_water_shortfall", "water-01", 20, 2) },
                new[] { new DailyStaffCapacity("assignment-1", "staff-1", "animal_care", 50, 2, species) });

            Assert.Equal(3, plan.Tasks.Count);
            Assert.Equal(2, plan.UnscheduledTasks.Count);
            var allocation = Assert.Single(plan.Allocations);
            Assert.Equal("water-01", allocation.WorkItemId);
            Assert.True(allocation.AllocatedWorkUnits > 0);
            Assert.True(allocation.UnallocatedWorkUnits > 0);
        }

        [Fact]
        public void BuildingScopedAssignmentOnlyReceivesMatchingBuildingDemand()
        {
            var buildingId = "barn-west";
            var staff = new[]
            {
                new DailyStaffCapacity("assignment-1", "staff-1", "animal_care", 50, 2, "cattle", buildingId)
            };
            var planner = new AnimalCareResourceDailyWorkPlanner();

            var matching = planner.Build(Signals("cattle", 5, 20, 50),
                new[] { new AnimalCareWorkDemandInput("clean_water_shortfall", "water-01", 4, 2, buildingId) }, staff);
            var matchingAllocation = Assert.Single(matching.Allocations);
            Assert.True(matchingAllocation.AllocatedWorkUnits > 0);

            var different = planner.Build(Signals("cattle", 5, 20, 50),
                new[] { new AnimalCareWorkDemandInput("clean_water_shortfall", "water-02", 4, 2, "barn-east") }, staff);
            Assert.Equal(0, Assert.Single(different.Allocations).AllocatedWorkUnits);
            Assert.Equal(4, different.Allocations[0].UnallocatedWorkUnits);
        }

        [Fact]
        public void RejectsWorkInputWithoutMatchingCurrentSignal()
        {
            Assert.Throws<ArgumentException>(() => new AnimalCareResourceDailyWorkPlanner().Build(
                Signals("cattle", 20, 20, 50),
                new[] { new AnimalCareWorkDemandInput("clean_water_shortfall", "water-01", 1, 1) },
                Array.Empty<DailyStaffCapacity>()));
        }

        [Fact]
        public void RejectsDuplicateReasonInputs()
        {
            Assert.Throws<ArgumentException>(() => new AnimalCareResourceDailyWorkPlanner().Build(
                Signals("cattle", 5, 35, 80),
                new[]
                {
                    new AnimalCareWorkDemandInput("clean_water_shortfall", "water-01", 1, 1),
                    new AnimalCareWorkDemandInput("clean_water_shortfall", "water-02", 1, 1)
                },
                Array.Empty<DailyStaffCapacity>()));
        }
    }
}