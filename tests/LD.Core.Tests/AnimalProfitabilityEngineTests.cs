using System;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalProfitabilityEngineTests
    {
        private static AnimalIdentity Cow() => new AnimalIdentity(
            AnimalId.NewId(), "cattle", "bali", "farm-a", AnimalSex.Female, default);

        private static AnimalMarketValuation Valuation(AnimalIdentity animal, string currency = "IDR")
        {
            var quote = new AnimalMarketQuote("quote-01", "cattle", "bali", "Bali",
                AnimalMarketUnit.LiveWeightKilogram, 65000m, currency,
                default, new SimulationTime(1000), "verified-market-survey");
            return new AnimalMarketValuationEngine().Assess(animal, quote, "Bali",
                250m, new SimulationTime(24));
        }

        [Fact]
        public void CalculatesNetMarginAndReturnFromExplicitRecordedCosts()
        {
            var animal = Cow();
            var result = new AnimalProfitabilityEngine().Build(animal.Id.ToString(),
                Valuation(animal), null, "IDR", 5000000m, 250000m,
                400000m, 150000m, 200000m, 100000m);

            Assert.Equal(16250000m, result.SaleValue);
            Assert.Equal(6100000m, result.TotalCost);
            Assert.Equal(10150000m, result.NetMargin);
            Assert.Equal(166.39m, result.ReturnOnCostPercent);
            Assert.Equal("verified-market-survey", result.MarketSourceReference);
        }

        [Fact]
        public void RejectsAnimalAndCurrencyMismatches()
        {
            var animal = Cow();
            var valuation = Valuation(animal);
            Assert.Throws<InvalidOperationException>(() =>
                new AnimalProfitabilityEngine().Build(AnimalId.NewId().ToString(),
                    valuation, null, "IDR", 0, 0, 0, 0, 0, 0));
            Assert.Throws<InvalidOperationException>(() =>
                new AnimalProfitabilityEngine().Build(animal.Id.ToString(),
                    valuation, null, "USD", 0, 0, 0, 0, 0, 0));
        }

        [Fact]
        public void RejectsNegativeRecordedCosts()
        {
            var animal = Cow();
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new AnimalProfitabilityEngine().Build(animal.Id.ToString(),
                    Valuation(animal), null, "IDR", -1, 0, 0, 0, 0, 0));
        }

        [Fact]
        public void ReturnsNullRoiWhenNoCostsAreRecorded()
        {
            var animal = Cow();
            var result = new AnimalProfitabilityEngine().Build(animal.Id.ToString(),
                Valuation(animal), null, "IDR", 0, 0, 0, 0, 0, 0);
            Assert.Equal(16250000m, result.NetMargin);
            Assert.Null(result.ReturnOnCostPercent);
        }
    }
}