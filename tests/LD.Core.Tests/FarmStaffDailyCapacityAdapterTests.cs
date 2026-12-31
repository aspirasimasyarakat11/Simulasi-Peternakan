using System;
using System.Collections.Generic;
using LivestockDynasty.Persistence;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class FarmStaffDailyCapacityAdapterTests
    {
        private static PersistedFarmStaffAssignment Assignment(
            string farm = "farm-1", string species = "cattle", string task = "animal_care",
            Guid? assignmentId = null, Guid? staffId = null, Guid? buildingId = null,
            double skill = 50)
        {
            return new PersistedFarmStaffAssignment(
                assignmentId ?? Guid.NewGuid(), staffId ?? Guid.NewGuid(), farm,
                "Worker", "stockperson", skill, buildingId, species, task, 24, null);
        }

        [Theory]
        [InlineData("cattle")]
        [InlineData("chicken")]
        [InlineData("goat")]
        [InlineData("sheep")]
        [InlineData("pig")]
        [InlineData("duck")]
        [InlineData("horse")]
        public void MapsExplicitHoursAndPreservesAssignmentScope(string species)
        {
            var assignmentId = Guid.NewGuid();
            var staffId = Guid.NewGuid();
            var buildingId = Guid.NewGuid();
            var assignment = Assignment(species: species, assignmentId: assignmentId,
                staffId: staffId, buildingId: buildingId, task: "animal_care", skill: 80);

            var capacity = Assert.Single(FarmStaffDailyCapacityAdapter.Create(
                "farm-1", new[] { assignment },
                new Dictionary<Guid, double> { [assignmentId] = 3.5 }));

            Assert.Equal(assignmentId.ToString("D"), capacity.AssignmentId);
            Assert.Equal(staffId.ToString("D"), capacity.StaffId);
            Assert.Equal("animal_care", capacity.TaskCode);
            Assert.Equal(species, capacity.SpeciesCode);
            Assert.Equal(buildingId.ToString("D"), capacity.BuildingId);
            Assert.Equal(80, capacity.SkillLevel);
            Assert.Equal(3.5, capacity.AvailableHours);
        }

        [Fact]
        public void DoesNotInferCapacityForAssignmentsWithoutExplicitHours()
        {
            var assigned = Assignment();
            var unconfigured = Assignment(task: "feeding");

            var capacities = FarmStaffDailyCapacityAdapter.Create(
                "farm-1", new[] { assigned, unconfigured },
                new Dictionary<Guid, double> { [assigned.AssignmentId] = 2 });

            var capacity = Assert.Single(capacities);
            Assert.Equal(assigned.AssignmentId.ToString("D"), capacity.AssignmentId);
            Assert.Equal(2, capacity.AvailableHours);
        }

        [Fact]
        public void RejectsCapacityInputForUnknownAssignment()
        {
            Assert.Throws<ArgumentException>(() => FarmStaffDailyCapacityAdapter.Create(
                "farm-1", new[] { Assignment() },
                new Dictionary<Guid, double> { [Guid.NewGuid()] = 2 }));
        }

        [Fact]
        public void RejectsCrossFarmAndDuplicateStaffAssignments()
        {
            Assert.Throws<ArgumentException>(() => FarmStaffDailyCapacityAdapter.Create(
                "farm-1", new[] { Assignment(farm: "farm-2") },
                new Dictionary<Guid, double>()));

            var staffId = Guid.NewGuid();
            var first = Assignment(staffId: staffId);
            var second = Assignment(staffId: staffId, task: "feeding");
            Assert.Throws<ArgumentException>(() => FarmStaffDailyCapacityAdapter.Create(
                "farm-1", new[] { first, second },
                new Dictionary<Guid, double>
                {
                    [first.AssignmentId] = 2,
                    [second.AssignmentId] = 1
                }));
        }

        [Fact]
        public void RejectsInvalidExplicitHoursAndSkillThroughDomainCapacity()
        {
            var assignment = Assignment();
            Assert.Throws<ArgumentOutOfRangeException>(() => FarmStaffDailyCapacityAdapter.Create(
                "farm-1", new[] { assignment },
                new Dictionary<Guid, double> { [assignment.AssignmentId] = -1 }));

            var invalidSkill = Assignment(skill: 101);
            Assert.Throws<ArgumentOutOfRangeException>(() => FarmStaffDailyCapacityAdapter.Create(
                "farm-1", new[] { invalidSkill },
                new Dictionary<Guid, double> { [invalidSkill.AssignmentId] = 1 }));
        }
    }
}