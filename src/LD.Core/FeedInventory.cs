using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>In-memory domain inventory; persistence adapter is responsible for durable transactions.</summary>
    public sealed class FeedInventory
    {
        private readonly Dictionary<string, FeedStock> _stocks =
            new Dictionary<string, FeedStock>(StringComparer.Ordinal);

        public IReadOnlyCollection<FeedStock> Stocks => _stocks.Values.ToArray();

        public void Receive(string ingredientId, double quantityKg)
        {
            if (string.IsNullOrWhiteSpace(ingredientId)) throw new ArgumentException("Ingredient ID is required.", nameof(ingredientId));
            if (!_stocks.TryGetValue(ingredientId, out var stock))
            {
                stock = new FeedStock(ingredientId, 0);
                _stocks.Add(ingredientId, stock);
            }
            stock.Add(quantityKg);
        }

        public double GetAvailable(string ingredientId)
        {
            return _stocks.TryGetValue(ingredientId ?? string.Empty, out var stock) ? stock.QuantityKgAsFed : 0;
        }

        public void ConsumeRation(IEnumerable<RationLine> ration)
        {
            if (ration == null) throw new ArgumentNullException(nameof(ration));
            var required = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var line in ration)
            {
                if (line == null) throw new ArgumentException("Ration cannot contain null lines.", nameof(ration));
                string id = line.Ingredient.IngredientId;
                required.TryGetValue(id, out double current);
                required[id] = current + line.QuantityKgAsFed;
            }

            foreach (var pair in required)
                if (GetAvailable(pair.Key) + 0.0000001 < pair.Value)
                    throw new InvalidOperationException("Insufficient feed stock: " + pair.Key);

            foreach (var pair in required)
                _stocks[pair.Key].Remove(pair.Value);
        }
    }
}
