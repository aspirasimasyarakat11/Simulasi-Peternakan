namespace LivestockDynasty.Species
{
    /// <summary>Feed quantity required beyond the farm's available stock.</summary>
    public sealed class FeedStockShortfall
    {
        public string IngredientId { get; }
        public double RequiredKgAsFed { get; }
        public double AvailableKgAsFed { get; }
        public double MissingKgAsFed { get; }

        internal FeedStockShortfall(string ingredientId, double required, double available)
        {
            IngredientId = ingredientId;
            RequiredKgAsFed = required;
            AvailableKgAsFed = available;
            MissingKgAsFed = required - available;
        }
    }
}