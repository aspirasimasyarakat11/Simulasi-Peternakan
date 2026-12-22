using System;

namespace LivestockDynasty.Core
{
    public sealed class RationLine
    {
        public FeedIngredient Ingredient { get; }
        public double QuantityKgAsFed { get; }

        public RationLine(FeedIngredient ingredient, double quantityKgAsFed)
        {
            Ingredient = ingredient ?? throw new ArgumentNullException(nameof(ingredient));
            if (double.IsNaN(quantityKgAsFed) || double.IsInfinity(quantityKgAsFed) || quantityKgAsFed < 0)
                throw new ArgumentOutOfRangeException(nameof(quantityKgAsFed));
            QuantityKgAsFed = quantityKgAsFed;
        }
    }
}
