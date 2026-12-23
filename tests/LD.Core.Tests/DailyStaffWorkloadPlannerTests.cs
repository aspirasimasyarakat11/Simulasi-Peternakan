using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class DailyStaffWorkloadPlannerTests
    {
        [Fact]
        public void SplitsHerdWorkAcrossEligibleStaffWithoutExceedingCapacity()
        {
            var plan = DailyStaffWorkloadPlanner.Plan(
                new[] { new DailyWorkDemand("cattle-pen-a", "feeding", 40, 10, "cattle", "barn-a") },
                new[]
                {
                    new DailyStaffCapacity("assign-a", "staff-a", "feeding", 50, 2, "cattle", "barn-a"),
                    new DailyStaffCapacity("assign-b", "staff-b", "feeding", 50, 3, null, "barn-a"),
                    new DailyStaffCapacity("assign-c", "staff-c", "feeding", 100, 8, "chicken", "barn-a"),
                    new DailyStaffCapacity("assign-d", "staff-d", "cleaning", 100, 8, "cattle", "barn-a")
                });

            var item = Assert.Single(plan);
            Assert.Equal(40, item.AllocatedWorkUnits, 10);
            Assert.Equal(0, item.UnallocatedWorkUnits, 10);
            Assert.Equal(2, item.Allocations.Count);
            Assert.Equal(20, item.Allocations[0].CompletedWorkUnits, 10);
            Assert.Equal(20, item.Allocations[1].CompletedWorkUnits, 10);
            Assert.Equal(2, item.Allocations[1].HoursUsed, 10);
        }

        [Fact]
        public void SharesOneAssignmentHoursAcrossMultipleDailyWorkItems()
        {
            var plan = DailyStaffWorkloadPlanner.Plan(
                new[]
                {
                    new DailyWorkDemand("pen-a", "feeding", 10, 10, "goat"),
                    new DailyWorkDemand("pen-b", "feeding", 20, 10, "goat")
                },
                new[] { new DailyStaffCapacity("assign-a", "staff-a", "feeding", 50, 2, "goat") });

            Assert.Equal(10, plan[0].AllocatedWorkUnits, 10);
            Assert.Equal(10, plan[1].AllocatedWorkUnits, 10);
            Assert.Equal(10, plan[1].UnallocatedWorkUnits, 10);
            Assert.Equal(2, plan[0].Allocations[0].HoursUsed + plan[1].Allocations[0].HoursUsed, 10);
        }

        [Fact]
        public void LeavesDemandUnallocatedWhenNoMatchingAssignmentExists()
        {
            var plan = DailyStaffWorkloadPlanner.Plan(
                new[] { new DailyWorkDemand("duck-house", "feeding", 12, 4, "duck", "house-a") },
                new[] { new DailyStaffCapacity("assign-a", "staff-a", "feeding", 100, 8, "chicken", "house-a") });

            Assert.Equal(0, plan[0].AllocatedWorkUnits, 10);
            Assert.Equal(12, plan[0].UnallocatedWorkUnits, 10);
            Assert.Empty(plan[0].Allocations);
        }

        [Fact]
        public void RejectsDuplicateWorkItemsAndDuplicateStaffAssignments()
        {
            var demand = new DailyWorkDemand("same", "cleaning", 1, 1);
            Assert.Throws<ArgumentException>(() => DailyStaffWorkloadPlanner.Plan(
                new[] { demand, demand }, Array.Empty<DailyStaffCapacity>()));

            var workerA = new DailyStaffCapacity("assign-a", "staff-a", "cleaning", 50, 1);
            var workerB = new DailyStaffCapacity("assign-b", "staff-a", "cleaning", 50, 1);
            Assert.Throws<ArgumentException>(() => DailyStaffWorkloadPlanner.Plan(
                new[] { demand }, new[] { workerA, workerB }));
        }
    }
}
