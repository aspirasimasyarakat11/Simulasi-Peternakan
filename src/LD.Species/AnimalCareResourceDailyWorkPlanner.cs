using System;
using System.Collections.Generic;
using System.Linq;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>Explicit operational workload inputs for one resource-care reason.</summary>
    public sealed class AnimalCareWorkDemandInput
    {
        public string ReasonCode { get; }
        public string WorkItemId { get; }
        public double RequestedWorkUnits { get; }
        public double BaseWorkUnitsPerHour { get; }
        public string BuildingId { get; }

        public AnimalCareWorkDemandInput(string reasonCode, string workItemId,
            double requestedWorkUnits, double baseWorkUnitsPerHour, string buildingId = null)
        {
            if (string.IsNullOrWhiteSpace(reasonCode)) throw new ArgumentException("Reason code is required.", nameof(reasonCode));
            if (string.IsNullOrWhiteSpace(workItemId)) throw new ArgumentException("Work item ID is required.", nameof(workItemId));
            ReasonCode = reasonCode.Trim();
            WorkItemId = workItemId.Trim();
            RequestedWorkUnits = requestedWorkUnits;
            BaseWorkUnitsPerHour = baseWorkUnitsPerHour;
            BuildingId = string.IsNullOrWhiteSpace(buildingId) ? null : buildingId.Trim();
            _ = new DailyWorkDemand(WorkItemId, "animal_care", requestedWorkUnits,
                baseWorkUnitsPerHour, buildingId: BuildingId);
        }
    }

    /// <summary>
    /// One daily plan snapshot. Tasks without an explicit demand remain visible as
    /// unscheduled; no work rate or workload quantity is inferred from biology.
    /// </summary>
    public sealed class AnimalCareResourceDailyWorkPlan
    {
        public IReadOnlyList<AnimalCareResourceTask> Tasks { get; }
        public IReadOnlyList<AnimalCareResourceTask> UnscheduledTasks { get; }
        public IReadOnlyList<DailyWorkPlanItem> Allocations { get; }

        internal AnimalCareResourceDailyWorkPlan(IReadOnlyList<AnimalCareResourceTask> tasks,
            IReadOnlyList<AnimalCareResourceTask> unscheduled,
            IReadOnlyList<DailyWorkPlanItem> allocations)
        {
            Tasks = tasks;
            UnscheduledTasks = unscheduled;
            Allocations = allocations;
        }
    }

    /// <summary>Builds a reviewable daily staff plan from validated care signals and explicit workload inputs.</summary>
    public sealed class AnimalCareResourceDailyWorkPlanner
    {
        public AnimalCareResourceDailyWorkPlan Build(AnimalCareResourceSignals signals,
            IEnumerable<AnimalCareWorkDemandInput> demandInputs,
            IEnumerable<DailyStaffCapacity> staff)
        {
            if (signals == null) throw new ArgumentNullException(nameof(signals));
            if (demandInputs == null) throw new ArgumentNullException(nameof(demandInputs));
            if (staff == null) throw new ArgumentNullException(nameof(staff));

            var tasks = new AnimalCareResourceTaskPlanner().BuildTasks(signals);
            var inputs = demandInputs.ToList();
            if (inputs.Any(x => x == null)) throw new ArgumentException("Demand inputs cannot contain null.", nameof(demandInputs));
            if (inputs.Select(x => x.ReasonCode).Distinct(StringComparer.Ordinal).Count() != inputs.Count)
                throw new ArgumentException("Each care reason may have only one workload input.", nameof(demandInputs));
            if (inputs.Select(x => x.WorkItemId).Distinct(StringComparer.Ordinal).Count() != inputs.Count)
                throw new ArgumentException("Work item IDs must be unique.", nameof(demandInputs));

            var taskByReason = tasks.ToDictionary(x => x.ReasonCode, StringComparer.Ordinal);
            foreach (var input in inputs)
                if (!taskByReason.ContainsKey(input.ReasonCode))
                    throw new ArgumentException("Workload input does not match a current care task: " + input.ReasonCode, nameof(demandInputs));

            var demands = inputs.Select(input =>
                AnimalCareResourceWorkDemandAdapter.CreateDemand(input.WorkItemId,
                    taskByReason[input.ReasonCode], input.RequestedWorkUnits,
                    input.BaseWorkUnitsPerHour, input.BuildingId)).ToList();
            var allocations = DailyStaffWorkloadPlanner.Plan(demands, staff);
            var scheduledReasons = new HashSet<string>(inputs.Select(x => x.ReasonCode), StringComparer.Ordinal);
            var unscheduled = tasks.Where(x => !scheduledReasons.Contains(x.ReasonCode)).ToList();
            return new AnimalCareResourceDailyWorkPlan(new List<AnimalCareResourceTask>(tasks).AsReadOnly(),
                unscheduled.AsReadOnly(), allocations);
        }
    }
}