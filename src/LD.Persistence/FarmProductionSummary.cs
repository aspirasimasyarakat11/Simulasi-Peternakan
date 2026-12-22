using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Farm-level production total grouped by output type and unit (never mixes units).</summary>
    public sealed class FarmProductionSummary
    {
        public ProductionOutputType OutputType { get; }
        public string UnitCode { get; }
        public double TotalQuantity { get; }
        public double QuantityWeightedQuality { get; }
        public long RecordCount { get; }
        public long DistinctLotCount { get; }
        public long FirstRecordedHour { get; }
        public long LastRecordedHour { get; }

        public FarmProductionSummary(ProductionOutputType outputType, string unitCode,
            double totalQuantity, double quantityWeightedQuality, long recordCount,
            long distinctLotCount, long firstRecordedHour, long lastRecordedHour)
        {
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
