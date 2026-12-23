using System;
using LivestockDynasty.Persistence;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class PersistedStaffAssignmentWorkTests
    {
        [Fact]
        public void AssignmentSkillDrivesWorkEstimate()
        {
            var assignment = new PersistedFarmStaffAssignment(
                Guid.NewGuid(), Guid.NewGuid(), "farm-1", "Worker A", "stockperson",
                100, null, "cattle", "feeding", 24, null);

            var result = assignment.EstimateWork(100, 4, 20);

            Assert.Equal(1.25, assignment.EfficiencyMultiplier, 10);
            Assert.Equal(100, result.CompletedWorkUnits, 10);
            Assert.Equal(0, result.RemainingWorkUnits, 10);
            Assert.Equal(4, result.HoursUsed, 10);
            Assert.True(result.IsComplete);
        }

        [Fact]
        public void AssignmentWorkEstimateLeavesUnfinishedDemandVisible()
        {
            var assignment = new PersistedFarmStaffAssignment(
                Guid.NewGuid(), Guid.NewGuid(), "farm-1", "Worker B", "stockperson",
                0, null, "chicken", "cleaning", 24, null);

            var result = assignment.EstimateWork(100, 4, 20);

            Assert.Equal(60, result.CompletedWorkUnits, 10);
            Assert.Equal(40, result.RemainingWorkUnits, 10);
            Assert.False(result.IsComplete);
        }

        [Fact]
        public void AssignmentCannotEstimateWithInvalidSkill()
        {
            var assignment = new PersistedFarmStaffAssignment(
                Guid.NewGuid(), Guid.NewGuid(), "farm-1", "Worker C", "stockperson",
                101, null, "goat", "feeding", 24, null);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                assignment.EstimateWork(10, 1, 10));
        }

        [Fact]
        public void DailyFeedingEstimateUsesAssignmentSkillAndWholeAnimalCapacity()
        {
            var assignment = new PersistedFarmStaffAssignment(
                Guid.NewGuid(), Guid.NewGuid(), "farm-1", "Worker D", "stockperson",
                50, null, "cattle", "feeding", 24, null);

            var result = assignment.EstimateDailyFeedingWorkload(
                1, "cattle", 12, 1, 24, 28, 2);

            Assert.Equal(8, result.CompletedAnimalCount);
            Assert.Equal(4, result.RemainingAnimalCount);
            Assert.Equal(4, result.HoursUsed, 10);
        }

        [Fact]
        public void DailyFeedingEstimateRespectsAssignmentEndAndSpeciesScope()
        {
            var assignment = new PersistedFarmStaffAssignment(
                Guid.NewGuid(), Guid.NewGuid(), "farm-1", "Worker E", "stockperson",
                100, null, "goat", "feeding", 24, 26);

            var result = assignment.EstimateDailyFeedingWorkload(
                1, "goat", 10, 1, 24, 32, 2);

            Assert.Equal(5, result.CompletedAnimalCount);
            Assert.Equal(0, result.HoursRemaining, 10);
            Assert.Throws<InvalidOperationException>(() =>
                assignment.EstimateDailyFeedingWorkload(1, "sheep", 10, 1, 24, 26, 2));
        }

        [Fact]
        public void DailyFeedingEstimateRejectsNonFeedingAssignments()
        {
            var assignment = new PersistedFarmStaffAssignment(
                Guid.NewGuid(), Guid.NewGuid(), "farm-1", "Worker F", "stockperson",
                80, null, null, "cleaning", 24, null);

            Assert.Throws<InvalidOperationException>(() =>
                assignment.EstimateDailyFeedingWorkload(1, "cattle", 2, 1, 24, 28, 2));
        }
    }
}