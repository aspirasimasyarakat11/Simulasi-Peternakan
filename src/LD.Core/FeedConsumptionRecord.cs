using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>Immutable snapshot of one animal's recorded feeding event.</summary>
    public sealed class FeedConsumptionRecord
    {
        private readonly ReadOnlyCollection<RationLine> _ration;
        public string AnimalId { get; }
        public SimulationTime RecordedAt { get; }
        public IReadOnlyList<RationLine> Ration => _ration;
        public double TotalQuantityKgAsFed { get; }
        public decimal TotalCost { get; }

        internal FeedConsumptionRecord(string animalId, SimulationTime recordedAt,
            IEnumerable<RationLine> ration, double totalQuantityKgAsFed, decimal totalCost)
        {
            AnimalId = animalId;
            RecordedAt = recordedAt;
            _ration = Array.AsReadOnly(ration.ToArray());
            TotalQuantityKgAsFed = totalQuantityKgAsFed;
            TotalCost = totalCost;
        }
    }
}
