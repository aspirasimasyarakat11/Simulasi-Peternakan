using System;

namespace LivestockDynasty.Core
{
    public sealed class FeedStock
    {
        public string IngredientId { get; }
        public double QuantityKgAsFed { get; private set; }

        public FeedStock(string ingredientId, double quantityKgAsFed)
        {
            if (string.IsNullOrWhiteSpace(ingredientId)) throw new ArgumentException("Ingredient ID is required.", nameof(ingredientId));
            ValidateQuantity(quantityKgAsFed, nameof(quantityKgAsFed));
            IngredientId = ingredientId.Trim();
            QuantityKgAsFed = quantityKgAsFed;
        }

        internal void Add(double quantityKg)
        {
            ValidateQuantity(quantityKg, nameof(quantityKg));
            double nextQuantity = QuantityKgAsFed + quantityKg;
            ValidateQuantity(nextQuantity, nameof(quantityKg));
            QuantityKgAsFed = nextQuantity;
        }

        internal void Remove(double quantityKg)
        {
            ValidateQuantity(quantityKg, nameof(quantityKg));
            if (quantityKg > QuantityKgAsFed + 0.0000001)
                throw new InvalidOperationException("Insufficient feed stock: " + IngredientId);
            QuantityKgAsFed = Math.Max(0, QuantityKgAsFed - quantityKg);
        }

        private static void ValidateQuantity(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}
