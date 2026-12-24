using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Measured farm production grouped by species, output category, and unit.
    /// It is not a revenue report; only completed sales belong in the finance ledger.
    /// </summary>
    public sealed class SpeciesProductionSummary
    {
        public string SpeciesCode { get; }
        public ProductionOutputType OutputType { get; }
        public string UnitCode { get; }
        public double TotalQuantity { get; }
        public double QuantityWeightedQuality { get; }
        public long RecordCount { get; }
        public long DistinctLotCount { get; }
        public long FirstRecordedHour { get; }
        public long LastRecordedHour { get; }

        public SpeciesProductionSummary(string speciesCode, ProductionOutputType outputType,
            string unitCode, double totalQuantity, double quantityWeightedQuality,
            long recordCount, long distinctLotCount, long firstRecordedHour, long lastRecordedHour)
        {
            SpeciesCode = speciesCode;
            OutputType = outputType;
            UnitCode = unitCode;
            TotalQuantity = totalQuantity;
            QuantityWeightedQuality = quantityWeightedQuality;
            RecordCount = recordCount;
            DistinctLotCount = distinctLotCount;
            FirstRecordedHour = firstRecordedHour;
            LastRecordedHour = lastRecordedHour;
        }
    }
}
