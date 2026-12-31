using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Adapts a reviewable resource-care task into caller-sized staff work demand.
    /// Existing persisted assignments use the established animal_care task code;
    /// the source task's specific reason remains available on AnimalCareResourceTask.
    /// Work units and base rates are operational inputs, not biological constants.
    /// Building scope is supplied explicitly by the caller when known.
    /// </summary>
    public static class AnimalCareResourceWorkDemandAdapter
    {
        public static DailyWorkDemand CreateDemand(string workItemId,
            AnimalCareResourceTask task, double requestedWorkUnits,
            double baseWorkUnitsPerHour, string buildingId = null)
        {
            if (task == null) throw new ArgumentNullException(nameof(task));
            return new DailyWorkDemand(workItemId, "animal_care", requestedWorkUnits,
                baseWorkUnitsPerHour, task.SpeciesCode, buildingId);
        }
    }
}