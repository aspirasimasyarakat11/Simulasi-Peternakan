using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Current traceable inventory balance for one production lot.</summary>
    public sealed class ProductionLotInventory
    {
        public string FarmId { get; }
        public string LotId { get; }
        public ProductionOutputType OutputType { get; }
        public string UnitCode { get; }
        public double QuantityProduced { get; }
        public double QuantityAvailable { get; }
        public double QuantityWeightedQuality { get; }
        public double AverageQuality => QuantityProduced <= 0 ? 0 : QuantityWeightedQuality / QuantityProduced;
        public long FirstRecordedHour { get; }
        public long LastRecordedHour { get; }

        public ProductionLotInventory(string farmId, string lotId, ProductionOutputType outputType,
            string unitCode, double quantityProduced, double quantityAvailable,
            double quantityWeightedQuality, long firstRecordedHour, long lastRecordedHour)
        {
            FarmId = farmId;
            LotId = lotId;
            OutputType = outputType;
            UnitCode = unitCode;
            QuantityProduced = quantityProduced;
            QuantityAvailable = quantityAvailable;
            QuantityWeightedQuality = quantityWeightedQuality;
            FirstRecordedHour = firstRecordedHour;
            LastRecordedHour = lastRecordedHour;
        }
    }
}
