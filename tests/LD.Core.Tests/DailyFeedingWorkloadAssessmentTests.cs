using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class DailyFeedingWorkloadAssessmentTests
    {
        [Fact]
        public void CapsDailyWorkAtWholeAnimalsAndReportsUnfinishedHerd()
        {
            var result = DailyFeedingWorkloadAssessmentEngine.Assess(
                simulationDay: 12, speciesCode: "cattle", eligibleAnimalCount: 12,
                workUnitsPerAnimal: 1, assignedHours: 4,
                baseWorkUnitsPerHour: 2, skillLevel: 50);

            Assert.Equal(12, result.SimulationDay);
            Assert.Equal("cattle", result.SpeciesCode);
            Assert.Equal(12, result.EligibleAnimalCount);
            Assert.Equal(8, result.CompletedAnimalCount);
            Assert.Equal(4, result.RemainingAnimalCount);
            Assert.Equal(12, result.RequestedWorkUnits);
            Assert.Equal(8, result.CompletedWorkUnits);
            Assert.Equal(4, result.HoursUsed, 10);
            Assert.Equal(0, result.HoursRemaining, 10);
            Assert.False(result.IsComplete);
        }

        [Fact]
        public void PreservesUnusedShiftWhenHerdFinishesEarly()
        {
            var result = DailyFeedingWorkloadAssessmentEngine.Assess(
                2, "chicken", 5, 1, 4, 2, 100);

            Assert.Equal(5, result.CompletedAnimalCount);
            Assert.Equal(0, result.RemainingAnimalCount);
            Assert.Equal(2, result.HoursUsed, 10);
            Assert.Equal(2, result.HoursRemaining, 10);
            Assert.True(result.IsComplete);
        }

        [Fact]
        public void SupportsDifferentOperationalWorkloadWeightsWithoutInventingRationNeeds()
        {
            var result = DailyFeedingWorkloadAssessmentEngine.Assess(
                4, "horse", 6, 1.5, 3, 2, 50);

            Assert.Equal(6, result.EligibleAnimalCount);
            Assert.Equal(4, result.CompletedAnimalCount);
            Assert.Equal(6, result.CompletedWorkUnits, 10);
            Assert.Equal(3, result.HoursUsed, 10);
        }

        [Fact]
        public void ZeroHerdIsAlreadyComplete()
        {
            var result = DailyFeedingWorkloadAssessmentEngine.Assess(
                0, "duck", 0, 1, 8, 2, 50);

            Assert.True(result.IsComplete);
            Assert.Equal(0, result.CompletedAnimalCount);
            Assert.Equal(8, result.HoursRemaining);
        }

        [Theory]
        [InlineData(-1, "cattle", 1, 1, 1, 1, 50)]
        [InlineData(0, "", 1, 1, 1, 1, 50)]
        [InlineData(0, "cattle", -1, 1, 1, 1, 50)]
        [InlineData(0, "cattle", 1, 0, 1, 1, 50)]
        [InlineData(0, "cattle", 1, 1, -1, 1, 50)]
        [InlineData(0, "cattle", 1, 1, 25, 1, 50)]
        [InlineData(0, "cattle", 1, 1, 1, 0, 101)]
        public void RejectsInvalidWorkloadInputs(long day, string species, int animals,
            double unitsPerAnimal, double hours, double rate, double skill)
        {
            Assert.ThrowsAny<ArgumentException>(() =>
                DailyFeedingWorkloadAssessmentEngine.Assess(day, species, animals,
                    unitsPerAnimal, hours, rate, skill));
        }
    }
}
