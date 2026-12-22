using System.Collections.Generic;

namespace LivestockDynasty.Core
{
    public sealed class AvianLayingResult
    {
        public IReadOnlyList<AvianEgg> EggsLaid { get; }
        public IReadOnlyList<AnimalProductionRecord> ProductionRecords { get; }
        public int AttemptsSkipped { get; }
        public bool HasMoreDueAttempts { get; }

        internal AvianLayingResult(IReadOnlyList<AvianEgg> eggsLaid,
            IReadOnlyList<AnimalProductionRecord> productionRecords,
            int attemptsSkipped, bool hasMoreDueAttempts)
        {
            EggsLaid = eggsLaid;
            ProductionRecords = productionRecords;
            AttemptsSkipped = attemptsSkipped;
            HasMoreDueAttempts = hasMoreDueAttempts;
        }
    }
}
