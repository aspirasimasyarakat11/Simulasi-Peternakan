using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>Append-only in-memory ledger for an animal's recorded production outputs.</summary>
    public sealed class AnimalProductionLedger
    {
        private readonly List<AnimalProductionRecord> _records = new List<AnimalProductionRecord>();
        public AnimalId AnimalId { get; }
        public IReadOnlyList<AnimalProductionRecord> Records => _records.AsReadOnly();

        public AnimalProductionLedger(AnimalId animalId) { AnimalId = animalId; }

        public void Append(AnimalProductionRecord record)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            if (record.AnimalId != AnimalId)
                throw new InvalidOperationException("Production record belongs to a different animal.");
            if (_records.Any(x => x.RecordId == record.RecordId))
                throw new InvalidOperationException("Production record is already in the ledger.");
            _records.Add(record);
        }

        public double TotalQuantity(ProductionOutputType outputType, string unitCode)
        {
            if (!Enum.IsDefined(typeof(ProductionOutputType), outputType))
                throw new ArgumentOutOfRangeException(nameof(outputType));
            if (string.IsNullOrWhiteSpace(unitCode))
                throw new ArgumentException("Unit code is required.", nameof(unitCode));
            string normalizedUnit = unitCode.Trim();
            return _records.Where(x => x.OutputType == outputType &&
                string.Equals(x.UnitCode, normalizedUnit, StringComparison.OrdinalIgnoreCase))
                .Sum(x => x.Quantity);
        }
    }
}