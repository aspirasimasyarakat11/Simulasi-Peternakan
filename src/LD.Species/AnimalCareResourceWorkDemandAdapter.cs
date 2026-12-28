using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Adapts a reviewable animal-care resource task into caller-sized staff work demand.
    /// Work units and base rates are operational inputs; this adapter does not infer
    /// task duration, biological demand, staff eligibility, or task completion.
    /// </summary>
    public static class AnimalCareResourceWorkDemandAdapter
    {
        public static DailyWorkDemand CreateDemand(string workItemId,
            AnimalCareResourceTask task, double requestedWorkUnits,
            double baseWorkUnitsPerHour)
        {
            if (task == null) throw new ArgumentNullException(nameof(task));
            return new DailyWorkDemand(workItemId, task.TaskCode, requestedWorkUnits,
                baseWorkUnitsPerHour, task.SpeciesCode);
        }
    }
}
