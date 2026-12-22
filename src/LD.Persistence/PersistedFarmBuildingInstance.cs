using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Current placed building state restored from the farm database.</summary>
    public sealed class PersistedFarmBuildingInstance
    {
        public Guid InstanceId { get; }
        public string FarmId { get; }
        public Guid BlueprintId { get; }
        public double PositionX { get; }
        public double PositionZ { get; }
        public double RotationDegrees { get; }
        public double ConstructionProgress { get; }
        public double StructuralCondition { get; }
        public bool IsOperational { get; }
        public SimulationTime PlacedAt { get; }
        public SimulationTime LastUpdatedAt { get; }

        public PersistedFarmBuildingInstance(Guid instanceId, string farmId, Guid blueprintId,
            double positionX, double positionZ, double rotationDegrees,
            double constructionProgress, double structuralCondition, bool isOperational,
            SimulationTime placedAt, SimulationTime lastUpdatedAt)
        {
            InstanceId = instanceId;
            FarmId = farmId;
            BlueprintId = blueprintId;
            PositionX = positionX;
            PositionZ = positionZ;
            RotationDegrees = rotationDegrees;
            ConstructionProgress = constructionProgress;
            StructuralCondition = structuralCondition;
            IsOperational = isOperational;
            PlacedAt = placedAt;
            LastUpdatedAt = lastUpdatedAt;
        }
    }

    public sealed class PersistedFarmBuildingStateEvent
    {
        public SimulationTime RecordedAt { get; }
        public double ConstructionProgress { get; }
        public double StructuralCondition { get; }
        public bool IsOperational { get; }
        public string Notes { get; }

        public PersistedFarmBuildingStateEvent(SimulationTime recordedAt, double constructionProgress,
            double structuralCondition, bool isOperational, string notes)
        {
            RecordedAt = recordedAt;
            ConstructionProgress = constructionProgress;
            StructuralCondition = structuralCondition;
            IsOperational = isOperational;
            Notes = notes;
        }
    }
}
