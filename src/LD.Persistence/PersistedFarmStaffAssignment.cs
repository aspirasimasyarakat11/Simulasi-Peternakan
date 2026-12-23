using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    public sealed class PersistedFarmStaffAssignment
    {
        public Guid AssignmentId { get; }
        public Guid StaffId { get; }
        public string FarmId { get; }
        public string StaffName { get; }
        public string RoleCode { get; }
        public double SkillLevel { get; }
        public double EfficiencyMultiplier => StaffWorkEstimate.EfficiencyFromSkill(SkillLevel);

        /// <summary>
        /// Estimates a whole-animal daily feeding workload within this assignment's active window.
        /// Workload units are configurable operational effort, not feed quantity or a biological constant.
        /// </summary>
        public DailyFeedingWorkloadAssessment EstimateDailyFeedingWorkload(long simulationDay,
            string speciesCode, int eligibleAnimalCount, double workUnitsPerAnimal,
            long shiftStartHour, long shiftEndHour, double baseWorkUnitsPerHour)
        {
            if (!string.Equals(TaskCode, "feeding", StringComparison.Ordinal))
                throw new InvalidOperationException("A feeding assignment is required.");
            if (string.IsNullOrWhiteSpace(speciesCode))
                throw new ArgumentException("Species code is required.", nameof(speciesCode));
            if (!string.IsNullOrWhiteSpace(SpeciesCode) &&
                !string.Equals(SpeciesCode, speciesCode, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The staff assignment is scoped to a different species.");
            if (shiftStartHour < 0 || shiftEndHour < shiftStartHour)
                throw new ArgumentOutOfRangeException(nameof(shiftStartHour));
            long dayStart = checked(simulationDay * 24);
            long dayEnd = checked(dayStart + 24);
            if (shiftStartHour < dayStart || shiftEndHour > dayEnd)
                throw new ArgumentOutOfRangeException(nameof(shiftStartHour),
                    "The feeding shift must remain within the requested simulation day.");

            long effectiveStart = Math.Max(shiftStartHour, Math.Max(dayStart, AssignedHour));
            long effectiveEnd = Math.Min(shiftEndHour, EndedHour ?? shiftEndHour);
            double availableHours = Math.Max(0, effectiveEnd - effectiveStart);
            return DailyFeedingWorkloadAssessmentEngine.Assess(simulationDay, speciesCode,
                eligibleAnimalCount, workUnitsPerAnimal, availableHours,
                baseWorkUnitsPerHour, SkillLevel);
        }

        /// <summary>Estimates the capacity of this persisted assignment for a caller-defined task demand.</summary>
        public StaffWorkEstimate EstimateWork(double requestedWorkUnits, double assignedHours,
            double baseWorkUnitsPerHour) => StaffWorkEstimate.CalculateForSkill(
                requestedWorkUnits, assignedHours, baseWorkUnitsPerHour, SkillLevel);
        public Guid? BuildingInstanceId { get; }
        public string SpeciesCode { get; }
        public string TaskCode { get; }
        public long AssignedHour { get; }
        public long? EndedHour { get; }

        public PersistedFarmStaffAssignment(Guid assignmentId, Guid staffId, string farmId,
            string staffName, string roleCode, double skillLevel, Guid? buildingInstanceId,
            string speciesCode, string taskCode, long assignedHour, long? endedHour)
        {
            AssignmentId = assignmentId;
            StaffId = staffId;
            FarmId = farmId;
            StaffName = staffName;
            RoleCode = roleCode;
            SkillLevel = skillLevel;
            BuildingInstanceId = buildingInstanceId;
            SpeciesCode = speciesCode;
            TaskCode = taskCode;
            AssignedHour = assignedHour;
            EndedHour = endedHour;
        }
    }

    public sealed class PersistedStaffAssignmentEvent
    {
        public long SimulationHour { get; }
        public int EventType { get; }
        public string Notes { get; }

        public PersistedStaffAssignmentEvent(long simulationHour, int eventType, string notes)
        {
            SimulationHour = simulationHour;
            EventType = eventType;
            Notes = notes;
        }
    }
}
