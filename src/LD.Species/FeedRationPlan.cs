using System.Collections.Generic;
using System.Collections.ObjectModel;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Immutable preview of one daily ration for an explicitly scoped animal class and
    /// production stage. A plan is executable only when the approved nutrient profile is
    /// satisfied and every ingredient is available in the supplied farm inventory.
    /// </summary>
    public sealed class FeedRationPlan
    {
        private readonly ReadOnlyCollection<FeedStockShortfall> _shortfalls;
        public string SpeciesCode { get; }
        public string Breed { get; }
        public string AnimalClass { get; }
        public string ProductionStage { get; }
        public double TotalQuantityKgAsFed { get; }
        public decimal EstimatedCost { get; }
        public string CurrencyCode { get; }
        public RationEvaluation NutrientEvaluation { get; }
        public IReadOnlyList<FeedStockShortfall> StockShortfalls => _shortfalls;
        public bool HasSufficientStock => _shortfalls.Count == 0;
        public bool IsExecutable => NutrientEvaluation.MeetsRequirements && HasSufficientStock;

        internal FeedRationPlan(string speciesCode, string breed, string animalClass,
            string productionStage, double totalQuantity, decimal estimatedCost,
            string currencyCode, RationEvaluation evaluation,
            IEnumerable<FeedStockShortfall> shortfalls)
        {
            SpeciesCode = speciesCode;
            Breed = breed;
            AnimalClass = animalClass;
            ProductionStage = productionStage;
            TotalQuantityKgAsFed = totalQuantity;
            EstimatedCost = estimatedCost;
            CurrencyCode = currencyCode;
            NutrientEvaluation = evaluation;
            _shortfalls = new List<FeedStockShortfall>(shortfalls).AsReadOnly();
        }
    }
}