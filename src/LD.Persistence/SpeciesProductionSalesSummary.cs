using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Realized sales from production lots, grouped without mixing species, output units,
    /// or currencies. A null species code represents an unresolved historical lot.
    /// </summary>
    public sealed class SpeciesProductionSalesSummary
    {
        public string SpeciesCode { get; }
        public ProductionOutputType OutputType { get; }
        public string UnitCode { get; }
        public string CurrencyCode { get; }
        public double QuantitySold { get; }
        public decimal RealizedRevenue { get; }
        public long SaleCount { get; }
        public long DistinctLotCount { get; }
        public long FirstSaleHour { get; }
        public long LastSaleHour { get; }

        public SpeciesProductionSalesSummary(string speciesCode, ProductionOutputType outputType,
            string unitCode, string currencyCode, double quantitySold, decimal realizedRevenue,
            long saleCount, long distinctLotCount, long firstSaleHour, long lastSaleHour)
        {
            SpeciesCode = speciesCode;
            OutputType = outputType;
            UnitCode = unitCode;
            CurrencyCode = currencyCode;
            QuantitySold = quantitySold;
            RealizedRevenue = realizedRevenue;
            SaleCount = saleCount;
            DistinctLotCount = distinctLotCount;
            FirstSaleHour = firstSaleHour;
            LastSaleHour = lastSaleHour;
        }
    }
}