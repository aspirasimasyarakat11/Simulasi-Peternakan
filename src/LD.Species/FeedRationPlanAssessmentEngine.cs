using System;
using System.Collections.Generic;
using System.Linq;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>Preflights nutrient fit, ration cost, and ingredient stock without mutating either ledger.</summary>
    public sealed class FeedRationPlanAssessmentEngine
    {
        private readonly SpeciesRationEvaluator _evaluator;

        public FeedRationPlanAssessmentEngine()
            : this(new SpeciesRationEvaluator())
        {
        }

        public FeedRationPlanAssessmentEngine(SpeciesRationEvaluator evaluator)
        {
            _evaluator = evaluator ?? throw new ArgumentNullException(nameof(evaluator));
        }

        /// <summary>
        /// Resolves the reviewed requirement profile from the catalog before evaluating a ration.
        /// Missing or unapproved profiles fail closed; no biological defaults are inferred.
        /// </summary>
        public FeedRationPlan Assess(string speciesCode, string breed, string animalClass,
            string productionStage, IEnumerable<RationLine> ration,
            SpeciesNutrientRequirementProfileCatalog profileCatalog, FeedInventory inventory,
            string currencyCode)
        {
            if (profileCatalog == null) throw new ArgumentNullException(nameof(profileCatalog));
            if (!profileCatalog.TryFindApproved(speciesCode, breed, animalClass,
                productionStage, out var approvedProfile))
                throw new InvalidOperationException(
                    "No approved nutrient requirement profile matches this animal scope.");

            return Assess(speciesCode, breed, animalClass, productionStage, ration,
                approvedProfile, inventory, currencyCode);
        }

        public FeedRationPlan Assess(string speciesCode, string breed, string animalClass,
            string productionStage, IEnumerable<RationLine> ration,
            SpeciesNutrientRequirementProfile approvedProfile, FeedInventory inventory,
            string currencyCode)
        {
            if (ration == null) throw new ArgumentNullException(nameof(ration));
            if (inventory == null) throw new ArgumentNullException(nameof(inventory));
            if (!IsCurrencyCode(currencyCode))
                throw new ArgumentException("A three-letter alphabetic currency code is required.", nameof(currencyCode));

            var lines = ration.ToArray();
            if (lines.Length == 0) throw new ArgumentException("A ration plan must contain at least one line.", nameof(ration));
            if (lines.Any(x => x == null)) throw new ArgumentException("Ration cannot contain null lines.", nameof(ration));

            var evaluation = _evaluator.Evaluate(speciesCode, breed, animalClass,
                productionStage, lines, approvedProfile);

            var required = new Dictionary<string, double>(StringComparer.Ordinal);
            double totalQuantity = 0;
            foreach (var line in lines)
            {
                totalQuantity += line.QuantityKgAsFed;
                if (double.IsNaN(totalQuantity) || double.IsInfinity(totalQuantity))
                    throw new ArgumentOutOfRangeException(nameof(ration), "Total ration quantity must be finite.");
                required.TryGetValue(line.Ingredient.IngredientId, out var current);
                var next = current + line.QuantityKgAsFed;
                if (double.IsNaN(next) || double.IsInfinity(next))
                    throw new ArgumentOutOfRangeException(nameof(ration), "Ingredient quantity must be finite.");
                required[line.Ingredient.IngredientId] = next;
            }

            var shortfalls = new List<FeedStockShortfall>();
            foreach (var item in required.OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                var available = inventory.GetAvailable(item.Key);
                if (available + 0.0000001 < item.Value)
                    shortfalls.Add(new FeedStockShortfall(item.Key, item.Value, available));
            }

            return new FeedRationPlan(speciesCode.Trim().ToLowerInvariant(), breed.Trim(),
                animalClass.Trim(), productionStage.Trim(), totalQuantity,
                evaluation.TotalCost, currencyCode.Trim().ToUpperInvariant(),
                evaluation, shortfalls);
        }

        private static bool IsCurrencyCode(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Trim().Length != 3) return false;
            foreach (var character in value.Trim())
                if (!((character >= 'A' && character <= 'Z') ||
                      (character >= 'a' && character <= 'z'))) return false;
            return true;
        }
    }
}