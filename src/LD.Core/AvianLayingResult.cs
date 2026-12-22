using System;
using System.Collections.Generic;

namespace LivestockDynasty.Core
{
    public sealed class AvianLayingResult
    {
        public IReadOnlyList<AvianEgg> EggsLaid { get; }
        public int AttemptsSkipped { get; }
        public bool HasMoreDueAttempts { get; }

        internal AvianLayingResult(IReadOnlyList<AvianEgg> eggsLaid, int attemptsSkipped, bool hasMoreDueAttempts)
        {
            EggsLaid = eggsLaid;
            AttemptsSkipped = attemptsSkipped;
            HasMoreDueAttempts = hasMoreDueAttempts;
        }
    }
}
