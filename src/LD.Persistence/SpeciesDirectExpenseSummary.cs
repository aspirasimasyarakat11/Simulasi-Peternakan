namespace LivestockDynasty.Persistence
{
    /// <summary>Actual direct animal-care expenses grouped by species, category and currency.</summary>
    public sealed class SpeciesDirectExpenseSummary
    {
        public string SpeciesCode { get; }
        public string CostCategory { get; }
        public string CurrencyCode { get; }
        public decimal ActualCost { get; }
        public long EventCount { get; }
        public long FirstHour { get; }
        public long LastHour { get; }

        public SpeciesDirectExpenseSummary(string speciesCode, string costCategory,
            string currencyCode, decimal actualCost, long eventCount, long firstHour, long lastHour)
        {
            SpeciesCode = speciesCode;
            CostCategory = costCategory;
            CurrencyCode = currencyCode;
            ActualCost = actualCost;
            EventCount = eventCount;
            FirstHour = firstHour;
            LastHour = lastHour;
        }
    }
}