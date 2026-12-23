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
