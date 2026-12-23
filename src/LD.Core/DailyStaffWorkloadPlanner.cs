using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>A staff member's available capacity for one daily task assignment.</summary>
    public sealed class DailyStaffCapacity
    {
        public string AssignmentId { get; }
        public string StaffId { get; }
        public string TaskCode { get; }
        public string SpeciesCode { get; }
        public string BuildingId { get; }
        public double SkillLevel { get; }
        public double AvailableHours { get; }

        public DailyStaffCapacity(string assignmentId, string staffId, string taskCode,
            double skillLevel, double availableHours, string speciesCode = null, string buildingId = null)
        {
            if (string.IsNullOrWhiteSpace(assignmentId)) throw new ArgumentException("Assignment ID is required.", nameof(assignmentId));
            if (string.IsNullOrWhiteSpace(staffId)) throw new ArgumentException("Staff ID is required.", nameof(staffId));
            if (string.IsNullOrWhiteSpace(taskCode)) throw new ArgumentException("Task code is required.", nameof(taskCode));
            StaffWorkEstimate.EfficiencyFromSkill(skillLevel);
            if (double.IsNaN(availableHours) || double.IsInfinity(availableHours) || availableHours < 0)
                throw new ArgumentOutOfRangeException(nameof(availableHours));
            AssignmentId = assignmentId.Trim();
            StaffId = staffId.Trim();
            TaskCode = taskCode.Trim();
            SkillLevel = skillLevel;
            AvailableHours = availableHours;
            SpeciesCode = Normalize(speciesCode);
            BuildingId = Normalize(buildingId);
        }

        private static string Normalize(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    /// <summary>Caller-supplied daily work demand; units and base rate must use the same task-specific definition.</summary>
    public sealed class DailyWorkDemand
    {
        public string WorkItemId { get; }
        public string TaskCode { get; }
        public double RequestedWorkUnits { get; }
        public double BaseWorkUnitsPerHour { get; }
        public string SpeciesCode { get; }
        public string BuildingId { get; }

        public DailyWorkDemand(string workItemId, string taskCode, double requestedWorkUnits,
            double baseWorkUnitsPerHour, string speciesCode = null, string buildingId = null)
        {
            if (string.IsNullOrWhiteSpace(workItemId)) throw new ArgumentException("Work item ID is required.", nameof(workItemId));
            if (string.IsNullOrWhiteSpace(taskCode)) throw new ArgumentException("Task code is required.", nameof(taskCode));
            if (double.IsNaN(requestedWorkUnits) || double.IsInfinity(requestedWorkUnits) || requestedWorkUnits < 0)
                throw new ArgumentOutOfRangeException(nameof(requestedWorkUnits));
            if (double.IsNaN(baseWorkUnitsPerHour) || double.IsInfinity(baseWorkUnitsPerHour) || baseWorkUnitsPerHour < 0
                || (requestedWorkUnits > 0 && baseWorkUnitsPerHour <= 0))
                throw new ArgumentOutOfRangeException(nameof(baseWorkUnitsPerHour));
            WorkItemId = workItemId.Trim();
            TaskCode = taskCode.Trim();
            RequestedWorkUnits = requestedWorkUnits;
            BaseWorkUnitsPerHour = baseWorkUnitsPerHour;
            SpeciesCode = Normalize(speciesCode);
            BuildingId = Normalize(buildingId);
        }

        private static string Normalize(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public sealed class DailyWorkAllocation
    {
        public string AssignmentId { get; }
        public double CompletedWorkUnits { get; }
        public double HoursUsed { get; }

        internal DailyWorkAllocation(string assignmentId, double completedWorkUnits, double hoursUsed)
        {
            AssignmentId = assignmentId;
            CompletedWorkUnits = completedWorkUnits;
            HoursUsed = hoursUsed;
        }
    }

    public sealed class DailyWorkPlanItem
    {
        public string WorkItemId { get; }
        public double RequestedWorkUnits { get; }
        public double AllocatedWorkUnits { get; }
        public double UnallocatedWorkUnits { get; }
        public IReadOnlyList<DailyWorkAllocation> Allocations { get; }

        internal DailyWorkPlanItem(string workItemId, double requested, double allocated,
            IReadOnlyList<DailyWorkAllocation> allocations)
        {
            WorkItemId = workItemId;
            RequestedWorkUnits = requested;
            AllocatedWorkUnits = allocated;
            UnallocatedWorkUnits = Math.Max(0, requested - allocated);
            Allocations = allocations;
        }
    }

    /// <summary>
    /// Plans daily task capacity only. It does not record completed work or infer biological demand;
    /// demand and task-specific base rates must be supplied by validated operational systems.
    /// </summary>
    public static class DailyStaffWorkloadPlanner
    {
        public static IReadOnlyList<DailyWorkPlanItem> Plan(
            IEnumerable<DailyWorkDemand> demands, IEnumerable<DailyStaffCapacity> staff)
        {
            if (demands == null) throw new ArgumentNullException(nameof(demands));
            if (staff == null) throw new ArgumentNullException(nameof(staff));
            var demandList = demands.ToList();
            var staffList = staff.ToList();
            if (demandList.Any(x => x == null)) throw new ArgumentException("Demand entries cannot be null.", nameof(demands));
            if (staffList.Any(x => x == null)) throw new ArgumentException("Staff entries cannot be null.", nameof(staff));
            if (demandList.Select(x => x.WorkItemId).Distinct(StringComparer.Ordinal).Count() != demandList.Count)
                throw new ArgumentException("Work item IDs must be unique.", nameof(demands));
            if (staffList.Select(x => x.AssignmentId).Distinct(StringComparer.Ordinal).Count() != staffList.Count
                || staffList.Select(x => x.StaffId).Distinct(StringComparer.Ordinal).Count() != staffList.Count)
                throw new ArgumentException("Each staff member and assignment may appear only once.", nameof(staff));

            var hoursRemaining = staffList.ToDictionary(x => x.AssignmentId, x => x.AvailableHours, StringComparer.Ordinal);
            var result = new List<DailyWorkPlanItem>();
            foreach (var demand in demandList)
            {
                var remaining = demand.RequestedWorkUnits;
                var allocations = new List<DailyWorkAllocation>();
                var eligible = staffList.Where(x => string.Equals(x.TaskCode, demand.TaskCode, StringComparison.Ordinal)
                    && (x.SpeciesCode == null || string.Equals(x.SpeciesCode, demand.SpeciesCode, StringComparison.Ordinal))
                    && (x.BuildingId == null || string.Equals(x.BuildingId, demand.BuildingId, StringComparison.Ordinal)))
                    .OrderBy(x => x.AssignmentId, StringComparer.Ordinal);
                foreach (var worker in eligible)
                {
                    if (remaining <= 1e-9) break;
                    var estimate = StaffWorkEstimate.CalculateForSkill(remaining,
                        hoursRemaining[worker.AssignmentId], demand.BaseWorkUnitsPerHour, worker.SkillLevel);
                    if (estimate.CompletedWorkUnits <= 0) continue;
                    allocations.Add(new DailyWorkAllocation(worker.AssignmentId,
                        estimate.CompletedWorkUnits, estimate.HoursUsed));
                    remaining = Math.Max(0, remaining - estimate.CompletedWorkUnits);
                    hoursRemaining[worker.AssignmentId] = Math.Max(0,
                        hoursRemaining[worker.AssignmentId] - estimate.HoursUsed);
                }
                result.Add(new DailyWorkPlanItem(demand.WorkItemId, demand.RequestedWorkUnits,
                    demand.RequestedWorkUnits - remaining, allocations.AsReadOnly()));
            }
            return result.AsReadOnly();
        }
    }
}
