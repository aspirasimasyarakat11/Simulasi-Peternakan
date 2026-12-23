using System.Collections.Generic;

namespace LivestockDynasty.Core
{
    public sealed class AvianLayingResult
    {
        public IReadOnlyList<AvianEgg> EggsLaid { get; }
        public IReadOnlyList<AnimalProductionRecord> ProductionRecords { get; }
        public IReadOnlyList<AvianLayingAttempt> Attempts { get; }
        public int AttemptsSkipped { get; }
        public bool HasMoreDueAttempts { get; }

        internal AvianLayingResult(IReadOnlyList<AvianEgg> eggsLaid,
            IReadOnlyList<AnimalProductionRecord> productionRecords,
            IReadOnlyList<AvianLayingAttempt> attempts, int attemptsSkipped, bool hasMoreDueAttempts)
        {
            EggsLaid = eggsLaid;
            ProductionRecords = productionRecords;
            Attempts = attempts;
            AttemptsSkipped = attemptsSkipped;
            HasMoreDueAttempts = hasMoreDueAttempts;
        }
    }
}
