using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    public enum AnimalMarketUnit { PerHead = 1, LiveWeightKilogram = 2 }

    /// <summary>
    /// An observed, time-bounded market quote. Prices are supplied by market data,
    /// never guessed by the simulation.
    /// </summary>
    public sealed class AnimalMarketQuote
    {
        public string QuoteId { get; }
        public string SpeciesCode { get; }
        public string BreedId { get; }
        public string MarketRegion { get; }
        public AnimalMarketUnit Unit { get; }
        public decimal UnitPrice { get; }
        public string CurrencyCode { get; }
        public SimulationTime ValidFrom { get; }
        public SimulationTime ValidUntil { get; }
        public string SourceReference { get; }

        public AnimalMarketQuote(string quoteId, string speciesCode, string breedId,
            string marketRegion, AnimalMarketUnit unit, decimal unitPrice, string currencyCode,
            SimulationTime validFrom, SimulationTime validUntil, string sourceReference)
        {
            if (string.IsNullOrWhiteSpace(quoteId)) throw new ArgumentException("Quote ID is required.", nameof(quoteId));
            if (string.IsNullOrWhiteSpace(speciesCode)) throw new ArgumentException("Species code is required.", nameof(speciesCode));
            if (string.IsNullOrWhiteSpace(breedId)) throw new ArgumentException("Breed ID is required.", nameof(breedId));
            if (string.IsNullOrWhiteSpace(marketRegion)) throw new ArgumentException("Market region is required.", nameof(marketRegion));
            if (!Enum.IsDefined(typeof(AnimalMarketUnit), unit)) throw new ArgumentOutOfRangeException(nameof(unit));
            if (unitPrice <= 0) throw new ArgumentOutOfRangeException(nameof(unitPrice));
            if (string.IsNullOrWhiteSpace(currencyCode)) throw new ArgumentException("Currency code is required.", nameof(currencyCode));
            if (validUntil < validFrom) throw new ArgumentException("Quote expiry precedes its start.", nameof(validUntil));
            if (string.IsNullOrWhiteSpace(sourceReference)) throw new ArgumentException("Market source reference is required.", nameof(sourceReference));

            QuoteId = quoteId.Trim();
            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            BreedId = breedId.Trim();
            MarketRegion = marketRegion.Trim();
            Unit = unit;
            UnitPrice = unitPrice;
            CurrencyCode = currencyCode.Trim().ToUpperInvariant();
            ValidFrom = validFrom;
            ValidUntil = validUntil;
            SourceReference = sourceReference.Trim();
        }
    }

    /// <summary>A named, auditable adjustment such as documented grade or breeding premium.</summary>
    public sealed class MarketValueAdjustment
    {
        public string Reason { get; }
        /// <summary>Fractional adjustment: 0.10 = +10%, -0.05 = -5%.</summary>
        public decimal Rate { get; }

        public MarketValueAdjustment(string reason, decimal rate)
        {
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Adjustment reason is required.", nameof(reason));
            if (rate <= -1m) throw new ArgumentOutOfRangeException(nameof(rate), "An adjustment cannot erase or invert the entire value.");
            Reason = reason.Trim();
            Rate = rate;
        }
    }

    public sealed class AnimalMarketValuation
    {
        public string QuoteId { get; }
        public AnimalId AnimalId { get; }
        public string MarketRegion { get; }
        public AnimalMarketUnit Unit { get; }
        public decimal Quantity { get; }
        public decimal BaseValue { get; }
        public decimal AdjustmentRate { get; }
        public decimal FinalValue { get; }
        /// <summary>Realized quote value per measured unit after all auditable adjustments.</summary>
        public decimal FinalValuePerUnit => FinalValue / Quantity;
        public string CurrencyCode { get; }
        public string SourceReference { get; }
        public IReadOnlyList<MarketValueAdjustment> Adjustments { get; }

        internal AnimalMarketValuation(AnimalMarketQuote quote, AnimalIdentity animal,
            decimal quantity, decimal baseValue, decimal adjustmentRate, decimal finalValue,
            IReadOnlyList<MarketValueAdjustment> adjustments)
        {
            QuoteId = quote.QuoteId;
            AnimalId = animal.Id;
            MarketRegion = quote.MarketRegion;
            Unit = quote.Unit;
            Quantity = quantity;
            BaseValue = baseValue;
            AdjustmentRate = adjustmentRate;
            FinalValue = finalValue;
            CurrencyCode = quote.CurrencyCode;
            SourceReference = quote.SourceReference;
            Adjustments = adjustments;
        }
    }

    public sealed class AnimalMarketValuationEngine
    {
        public AnimalMarketValuation Assess(AnimalIdentity animal, AnimalMarketQuote quote,
            string marketRegion, decimal measuredQuantity, SimulationTime assessedAt,
            IEnumerable<MarketValueAdjustment> adjustments = null)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (quote == null) throw new ArgumentNullException(nameof(quote));
            if (string.IsNullOrWhiteSpace(marketRegion)) throw new ArgumentException("Market region is required.", nameof(marketRegion));
            if (measuredQuantity <= 0) throw new ArgumentOutOfRangeException(nameof(measuredQuantity));
            if (!string.Equals(animal.SpeciesCode, quote.SpeciesCode, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Market quote species does not match the animal.");
            if (!string.Equals(animal.BreedId, quote.BreedId, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Market quote breed does not match the animal.");
            if (!string.Equals(marketRegion.Trim(), quote.MarketRegion, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Market quote region does not match the selected market.");
            if (assessedAt < quote.ValidFrom || assessedAt > quote.ValidUntil)
                throw new InvalidOperationException("Market quote is not valid at the assessment time.");
            if (quote.Unit == AnimalMarketUnit.PerHead && measuredQuantity != 1m)
                throw new ArgumentException("Per-head valuation quantity must be exactly one.", nameof(measuredQuantity));

            var applied = (adjustments ?? Enumerable.Empty<MarketValueAdjustment>()).ToList();
            if (applied.Any(x => x == null)) throw new ArgumentException("Adjustment entries cannot be null.", nameof(adjustments));
            decimal totalRate = applied.Sum(x => x.Rate);
            if (totalRate <= -1m) throw new InvalidOperationException("Combined adjustments cannot reduce value to zero or below.");

            decimal baseValue = checked(quote.UnitPrice * measuredQuantity);
            decimal finalValue = decimal.Round(checked(baseValue * (1m + totalRate)), 2, MidpointRounding.AwayFromZero);
            return new AnimalMarketValuation(quote, animal, measuredQuantity, baseValue,
                totalRate, finalValue, applied.AsReadOnly());
        }
    }
}