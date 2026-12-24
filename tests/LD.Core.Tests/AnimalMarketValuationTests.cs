using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalMarketValuationTests
    {
        private static AnimalIdentity Cow() => new AnimalIdentity(
            AnimalId.NewId(), "cattle", "bali", "farm-a", AnimalSex.Female, default);

        private static AnimalMarketQuote Quote(AnimalMarketUnit unit = AnimalMarketUnit.LiveWeightKilogram,
            SimulationTime? from = null, SimulationTime? until = null) =>
            new AnimalMarketQuote("quote-001", "cattle", "bali", "Bali",
                unit, 65000m, "IDR", from ?? default, until ?? new SimulationTime(1000),
                "market-survey-2026-12");

        [Fact]
        public void CalculatesLiveWeightValueAndAuditableAdjustments()
        {
            var result = new AnimalMarketValuationEngine().Assess(Cow(), Quote(),
                "Bali", 250m, new SimulationTime(24),
                new[] { new MarketValueAdjustment("documented grade premium", 0.10m),
                        new MarketValueAdjustment("health discount", -0.02m) });

            Assert.Equal(16250000m, result.BaseValue);
            Assert.Equal(0.08m, result.AdjustmentRate);
            Assert.Equal(17550000m, result.FinalValue);
            Assert.Equal(70200m, result.FinalValuePerUnit);
            Assert.Equal("market-survey-2026-12", result.SourceReference);
            Assert.Equal(2, result.Adjustments.Count);
        }

        [Fact]
        public void PerHeadQuoteRequiresOneHead()
        {
            var engine = new AnimalMarketValuationEngine();
            var quote = Quote(AnimalMarketUnit.PerHead);
            var result = engine.Assess(Cow(), quote, "Bali", 1m, new SimulationTime(1));
            Assert.Equal(65000m, result.FinalValue);

            Assert.Throws<ArgumentException>(() =>
                engine.Assess(Cow(), quote, "Bali", 2m, new SimulationTime(1)));
        }

        [Fact]
        public void RejectsWrongSpeciesBreedRegionAndExpiredQuotes()
        {
            var engine = new AnimalMarketValuationEngine();
            var animal = Cow();
            Assert.Throws<InvalidOperationException>(() =>
                engine.Assess(animal, new AnimalMarketQuote("q", "goat", "bali", "Bali",
                    AnimalMarketUnit.PerHead, 1m, "IDR", default, new SimulationTime(10), "source"),
                    "Bali", 1m, new SimulationTime(1)));
            Assert.Throws<InvalidOperationException>(() =>
                engine.Assess(animal, new AnimalMarketQuote("q", "cattle", "angus", "Bali",
                    AnimalMarketUnit.PerHead, 1m, "IDR", default, new SimulationTime(10), "source"),
                    "Bali", 1m, new SimulationTime(1)));
            Assert.Throws<InvalidOperationException>(() =>
                engine.Assess(animal, Quote(), "Jakarta", 1m, new SimulationTime(1)));
            Assert.Throws<InvalidOperationException>(() =>
                engine.Assess(animal, Quote(until: new SimulationTime(10)),
                    "Bali", 1m, new SimulationTime(11)));
        }

        [Fact]
        public void RejectsInvalidQuantitiesAndValueErasingAdjustments()
        {
            var engine = new AnimalMarketValuationEngine();
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                engine.Assess(Cow(), Quote(), "Bali", 0m, new SimulationTime(1)));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new MarketValueAdjustment("invalid", -1m));
            Assert.Throws<InvalidOperationException>(() =>
                engine.Assess(Cow(), Quote(), "Bali", 100m, new SimulationTime(1),
                    new[] { new MarketValueAdjustment("discount", -0.6m),
                            new MarketValueAdjustment("second discount", -0.5m) }));
        }

        [Fact]
        public void RejectsQuotesWithoutTraceableSource()
        {
            Assert.Throws<ArgumentException>(() => new AnimalMarketQuote(
                "q", "cattle", "bali", "Bali", AnimalMarketUnit.PerHead,
                1m, "IDR", default, new SimulationTime(10), " "));
        }
    }
}