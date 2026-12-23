namespace LivestockDynasty.Persistence
{
    /// <summary>Immutable ingredient-level ration data captured when feed was offered.</summary>
    public sealed class AnimalFeedConsumptionLineSnapshot
    {
        public int LineNumber { get; }
        public string IngredientId { get; }
        public double QuantityKgAsFed { get; }
        public double DryMatterFraction { get; }
        public double CrudeProteinGramsPerKgDm { get; }
        public double MetabolizableEnergyMjPerKgDm { get; }
        public decimal CostPerKgAsFed { get; }

        internal AnimalFeedConsumptionLineSnapshot(int lineNumber, string ingredientId,
            double quantityKgAsFed, double dryMatterFraction, double crudeProteinGramsPerKgDm,
            double metabolizableEnergyMjPerKgDm, decimal costPerKgAsFed)
        {
            LineNumber = lineNumber;
            IngredientId = ingredientId;
            QuantityKgAsFed = quantityKgAsFed;
            DryMatterFraction = dryMatterFraction;
            CrudeProteinGramsPerKgDm = crudeProteinGramsPerKgDm;
            MetabolizableEnergyMjPerKgDm = metabolizableEnergyMjPerKgDm;
            CostPerKgAsFed = costPerKgAsFed;
        }
    }
}
