using System;
using System.Collections.Generic;
using System.Linq;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Converts persisted active farm assignments into planner capacity only when the caller
    /// supplies an explicit available-hours value for that assignment. Assignment timestamps
    /// are not interpreted as shifts, and no work rate or demand is inferred here.
    /// </summary>
    public static class FarmStaffDailyCapacityAdapter
    {
        public static IReadOnlyList<DailyStaffCapacity> Create(
            string farmId,
            IEnumerable<PersistedFarmStaffAssignment> activeAssignments,
            IReadOnlyDictionary<Guid, double> explicitAvailableHoursByAssignment)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (activeAssignments == null)
                throw new ArgumentNullException(nameof(activeAssignments));
            if (explicitAvailableHoursByAssignment == null)
                throw new ArgumentNullException(nameof(explicitAvailableHoursByAssignment));

            string normalizedFarmId = farmId.Trim();
            var assignments = activeAssignments.ToList();
            if (assignments.Any(x => x == null))
                throw new ArgumentException("Assignments cannot contain null.", nameof(activeAssignments));
            if (assignments.Any(x => !string.Equals(x.FarmId, normalizedFarmId, StringComparison.Ordinal)))
                throw new ArgumentException("Every assignment must belong to the requested farm.", nameof(activeAssignments));
            if (assignments.Select(x => x.AssignmentId).Distinct().Count() != assignments.Count)
                throw new ArgumentException("Assignment IDs must be unique.", nameof(activeAssignments));

            var byId = assignments.ToDictionary(x => x.AssignmentId);
            foreach (var requested in explicitAvailableHoursByAssignment)
                if (!byId.ContainsKey(requested.Key))
                    throw new ArgumentException("Available-hours input references an assignment not present in the active farm assignment set: " + requested.Key,
                        nameof(explicitAvailableHoursByAssignment));

            var included = assignments
                .Where(x => explicitAvailableHoursByAssignment.ContainsKey(x.AssignmentId))
                .ToList();
            if (included.Select(x => x.StaffId).Distinct().Count() != included.Count)
                throw new ArgumentException("A staff member cannot contribute capacity through multiple active assignments.",
                    nameof(activeAssignments));

            var result = new List<DailyStaffCapacity>(included.Count);
            foreach (var assignment in included)
            {
                double hours = explicitAvailableHoursByAssignment[assignment.AssignmentId];
                result.Add(new DailyStaffCapacity(
                    assignment.AssignmentId.ToString("D"),
                    assignment.StaffId.ToString("D"),
                    assignment.TaskCode,
                    assignment.SkillLevel,
                    hours,
                    assignment.SpeciesCode,
                    assignment.BuildingInstanceId.HasValue
                        ? assignment.BuildingInstanceId.Value.ToString("D")
                        : null));
            }
            return result.AsReadOnly();
        }
    }
}