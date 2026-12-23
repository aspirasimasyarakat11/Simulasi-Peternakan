namespace LivestockDynasty.Core
{
    /// <summary>
    /// Apparent disappearance calculated from offered feed less measured refusal and spillage.
    /// Nutrient quantities describe the disappeared feed, not absorption or assimilation.
    /// </summary>
    public sealed class FeedDisappearanceLine
    {
        public int LineNumber { get; }
        public string IngredientId { get; }
        public double OfferedKgAsFed { get; }
        public double RefusedKgAsFed { get; }
        public double SpilledKgAsFed { get; }
        public double ApparentDisappearanceKgAsFed { get; }
        public double ApparentDryMatterDisappearanceKg { get; }
        public double CrudeProteinInDisappearedFeedGrams { get; }
        public double MetabolizableEnergyInDisappearedFeedMj { get; }
        public bool AllRefusalsAndSpillageMeasured { get; }

        internal FeedDisappearanceLine(int lineNumber, FeedIngredient ingredient,
            double offered, double refused, double spilled, bool lossesMeasured)
        {
            LineNumber = lineNumber;
            IngredientId = ingredient.IngredientId;
            OfferedKgAsFed = offered;
            RefusedKgAsFed = refused;
            SpilledKgAsFed = spilled;
            ApparentDisappearanceKgAsFed = offered - refused - spilled;
            ApparentDryMatterDisappearanceKg = ApparentDisappearanceKgAsFed * ingredient.DryMatterFraction;
            CrudeProteinInDisappearedFeedGrams = ApparentDryMatterDisappearanceKg * ingredient.CrudeProteinGramsPerKgDm;
            MetabolizableEnergyInDisappearedFeedMj = ApparentDryMatterDisappearanceKg * ingredient.MetabolizableEnergyMjPerKgDm;
            AllRefusalsAndSpillageMeasured = lossesMeasured;
        }
    }
}
