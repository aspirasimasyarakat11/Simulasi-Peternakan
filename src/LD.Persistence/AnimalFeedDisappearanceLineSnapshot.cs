namespace LivestockDynasty.Persistence
{
    /// <summary>Persisted measurement and apparent-disappearance values for one ration line.</summary>
    public sealed class AnimalFeedDisappearanceLineSnapshot
    {
        public int LineNumber { get; }
        public string IngredientId { get; }
        public double OfferedKgAsFed { get; }
        public double RefusedKgAsFed { get; }
        public double SpilledKgAsFed { get; }
        public double ApparentDisappearanceKgAsFed { get; }
        public double ApparentDryMatterDisappearanceKg { get; }
        public double CrudeProteinDisappearedGrams { get; }
        public double MetabolizableEnergyDisappearedMj { get; }
        public bool AllLossesMeasured { get; }

        internal AnimalFeedDisappearanceLineSnapshot(int lineNumber, string ingredientId,
            double offered, double refused, double spilled, double disappearance,
            double dryMatter, double protein, double energy, bool allLossesMeasured)
        {
            LineNumber = lineNumber;
            IngredientId = ingredientId;
            OfferedKgAsFed = offered;
            RefusedKgAsFed = refused;
            SpilledKgAsFed = spilled;
            ApparentDisappearanceKgAsFed = disappearance;
            ApparentDryMatterDisappearanceKg = dryMatter;
            CrudeProteinDisappearedGrams = protein;
            MetabolizableEnergyDisappearedMj = energy;
            AllLossesMeasured = allLossesMeasured;
        }
    }
}
