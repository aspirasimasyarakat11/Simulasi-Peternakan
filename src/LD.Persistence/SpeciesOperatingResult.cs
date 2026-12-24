namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Realized operating result for one species and one currency in a reporting window.
    /// Shared payroll and farm overhead are intentionally not allocated to species.
    /// </summary>
    public sealed class SpeciesOperatingResult
    {
        public string SpeciesCode { get; }
        public string CurrencyCode { get; }
        public decimal RealizedRevenue { get; }
        public decimal FeedCost { get; }
        public decimal VeterinaryCost { get; }
        public decimal OtherDirectCost { get; }
        public decimal TotalDirectOperatingCost { get; }
        public decimal NetOperatingResult { get; }
        public long SaleCount { get; }
        public long ExpenseEventCount { get; }

        public SpeciesOperatingResult(string speciesCode, string currencyCode,
            decimal realizedRevenue, decimal feedCost, decimal veterinaryCost,
            decimal otherDirectCost, long saleCount, long expenseEventCount)
        {
            SpeciesCode = speciesCode;
            CurrencyCode = currencyCode;
            RealizedRevenue = realizedRevenue;
            FeedCost = feedCost;
            VeterinaryCost = veterinaryCost;
            OtherDirectCost = otherDirectCost;
            TotalDirectOperatingCost = checked(feedCost + veterinaryCost + otherDirectCost);
            NetOperatingResult = checked(realizedRevenue - TotalDirectOperatingCost);
            SaleCount = saleCount;
            ExpenseEventCount = expenseEventCount;
        }
    }
}