using LivestockDynasty.Species;

namespace LivestockDynasty.Persistence
{
    /// <summary>Farm-owned reusable building design and its immutable construction cost lines.</summary>
    public sealed class PersistedBuildingBlueprint
    {
        public string FarmId { get; }
        public BuildingBlueprint Blueprint { get; }

        public PersistedBuildingBlueprint(string farmId, BuildingBlueprint blueprint)
        {
            FarmId = farmId;
            Blueprint = blueprint;
        }
    }
}
