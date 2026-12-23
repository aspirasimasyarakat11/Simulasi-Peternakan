using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>Coordinates an individual feeding event with feed stock and farm cash accounting.</summary>
    public sealed class IndividualFeedConsumptionService
    {
        public FeedConsumptionRecord RecordFeeding(string animalId, SimulationTime at,
            IEnumerable<RationLine> ration, FeedInventory inventory, FarmFinanceLedger finances,
            string referenceCode)
        {
            if (string.IsNullOrWhiteSpace(animalId))
                throw new ArgumentException("Animal ID is required.", nameof(animalId));
            if (ration == null) throw new ArgumentNullException(nameof(ration));
            if (inventory == null) throw new ArgumentNullException(nameof(inventory));
            if (finances == null) throw new ArgumentNullException(nameof(finances));
            if (string.IsNullOrWhiteSpace(referenceCode))
                throw new ArgumentException("A unique feeding reference code is required.", nameof(referenceCode));

            var lines = ration.ToArray();
            if (lines.Length == 0) throw new ArgumentException("A feeding event must contain at least one ration line.", nameof(ration));

            decimal totalCost = 0;
            double totalAsFedKg = 0;
            foreach (var line in lines)
            {
                if (line == null) throw new ArgumentException("Ration cannot contain null lines.", nameof(ration));
                totalAsFedKg += line.QuantityKgAsFed;
                if (double.IsNaN(totalAsFedKg) || double.IsInfinity(totalAsFedKg))
                    throw new ArgumentOutOfRangeException(nameof(ration), "Total ration quantity must be finite.");
                try
                {
                    totalCost = checked(totalCost + checked((decimal)line.QuantityKgAsFed * line.Ingredient.CostPerKgAsFed));
                }
                catch (OverflowException)
                {
                    throw new ArgumentOutOfRangeException(nameof(ration), "Ration cost exceeds the supported currency range.");
                }
            }

            if (totalAsFedKg <= 0)
                throw new ArgumentException("A feeding event must provide a positive quantity.", nameof(ration));

            // Preflight inventory and funds before changing either ledger.
            var required = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var line in lines)
            {
                string id = line.Ingredient.IngredientId;
                required.TryGetValue(id, out double current);
                required[id] = current + line.QuantityKgAsFed;
            }
            foreach (var pair in required)
                if (inventory.GetAvailable(pair.Key) + 0.0000001 < pair.Value)
                    throw new InvalidOperationException("Insufficient feed stock: " + pair.Key);
            if (totalCost > finances.Balance)
                throw new InvalidOperationException("Insufficient farm funds for feeding cost.");

            if (totalCost > 0)
                finances.Spend(at, FinanceTransactionType.OperatingCost, totalCost,
                    "Feed consumed by animal " + animalId.Trim(), referenceCode.Trim());

            inventory.ConsumeRation(lines);
            return new FeedConsumptionRecord(animalId.Trim(), at, lines, totalAsFedKg, totalCost);
        }
    }
}
