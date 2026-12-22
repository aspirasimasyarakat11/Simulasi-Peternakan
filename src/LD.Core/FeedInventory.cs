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
            if (string.IsNullOrWhiteSpace(ingredientId))
                throw new ArgumentException("Ingredient ID is required.", nameof(ingredientId));

            string normalizedId = ingredientId.Trim();
            if (!_stocks.TryGetValue(normalizedId, out var stock))
            {
                // Validate before mutating the dictionary, so invalid receipts leave no empty stock entry.
                stock = new FeedStock(normalizedId, quantityKg);
                _stocks.Add(normalizedId, stock);
                return;
            }

            stock.Add(quantityKg);
        }

        public double GetAvailable(string ingredientId)
        {
            string normalizedId = ingredientId?.Trim() ?? string.Empty;
            return _stocks.TryGetValue(normalizedId, out var stock) ? stock.QuantityKgAsFed : 0;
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
                double total = current + line.QuantityKgAsFed;
                if (double.IsNaN(total) || double.IsInfinity(total))
                    throw new ArgumentOutOfRangeException(nameof(ration), "Combined ingredient quantity must be finite.");
                required[id] = total;
            }

            // Preflight every ingredient before changing any stock.
            foreach (var pair in required)
                if (GetAvailable(pair.Key) + 0.0000001 < pair.Value)
                    throw new InvalidOperationException("Insufficient feed stock: " + pair.Key);

            foreach (var pair in required)
                _stocks[pair.Key].Remove(pair.Value);
        }
    }
}
