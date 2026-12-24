using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Revenue and sold quantity from completed production-lot sales, grouped without
    /// combining species, output types, units, or currencies. A null species is unresolved legacy provenance.
    /// </summary>
    public sealed class SpeciesProductionSalesSummary
    {
        public string SpeciesCode { get; }
        public ProductionOutputType OutputType { get; }
        public string UnitCode { get; }
        public string CurrencyCode { get; }
        public decimal QuantitySold { get; }
        public decimal RealizedRevenue { get; }
        public long SaleCount { get; }
        public long FirstSaleHour { get; }
        public long LastSaleHour { get; }

        public SpeciesProductionSalesSummary(string speciesCode, ProductionOutputType outputType,
            string unitCode, string currencyCode, decimal quantitySold, decimal realizedRevenue,
            long saleCount, long firstSaleHour, long lastSaleHour)
        {
            SpeciesCode = speciesCode;
            OutputType = outputType;
            UnitCode = unitCode;
            CurrencyCode = currencyCode;
            QuantitySold = quantitySold;
            RealizedRevenue = realizedRevenue;
            SaleCount = saleCount;
            FirstSaleHour = firstSaleHour;
            LastSaleHour = lastSaleHour;
        }
    }
}