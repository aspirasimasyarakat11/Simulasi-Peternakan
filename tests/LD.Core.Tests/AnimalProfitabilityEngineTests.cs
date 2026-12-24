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

        private static PersistedAnimalSaleSettlement Settlement(AnimalIdentity animal, decimal price = 15000000m)
            => new PersistedAnimalSaleSettlement(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                animal.Id, "farm-a", "farm-b", new SimulationTime(48), price,
                "IDR", 5000000m, 15000000m, "animal-sale-001");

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
            Assert.False(result.IsSettledSale);
        }

        [Fact]
        public void CalculatesRealizedMarginFromPersistedSaleSettlement()
        {
            var animal = Cow();
            var settlement = Settlement(animal);
            var report = new AnimalProfitabilityEngine().BuildFromSettlement(settlement,
                null, 5000000m, 250000m, 400000m, 150000m, 200000m, 100000m);

            Assert.True(report.IsSettledSale);
            Assert.Equal(15000000m, report.SaleValue);
            Assert.Equal(6100000m, report.TotalCost);
            Assert.Equal(8900000m, report.NetMargin);
            Assert.Equal(settlement.TransferId.ToString("D"), report.SaleSettlementId);
            Assert.Equal("farm-a", report.SellerFarmId);
            Assert.Equal("animal-sale-001", report.SaleReferenceCode);
            Assert.Null(report.MarketQuoteId);
        }

        [Fact]
        public void UsesActualSettledPriceRatherThanAnEarlierMarketQuote()
        {
            var animal = Cow();
            var valuation = Valuation(animal);
            var settlement = Settlement(animal, 14000000m);
            var engine = new AnimalProfitabilityEngine();
            var estimate = engine.Build(animal.Id.ToString(), valuation, null,
                "IDR", 0, 0, 0, 0, 0, 0);
            var realized = engine.BuildFromSettlement(settlement, null,
                0, 0, 0, 0, 0, 0);

            Assert.Equal(16250000m, estimate.SaleValue);
            Assert.Equal(14000000m, realized.SaleValue);
            Assert.Equal(14000000m, realized.NetMargin);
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
        public void RejectsNonPositiveSettlementPrice()
        {
            var animal = Cow();
            Assert.Throws<InvalidOperationException>(() =>
                new AnimalProfitabilityEngine().BuildFromSettlement(Settlement(animal, 0m),
                    null, 0, 0, 0, 0, 0, 0));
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