using System;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class RealizedAnimalSaleProfitabilityProjectorTests
    {
        private static PersistedAnimalSaleSettlement Settlement(string currency = "IDR")
        {
            return new PersistedAnimalSaleSettlement(Guid.NewGuid(), Guid.NewGuid(),
                Guid.NewGuid(), AnimalId.NewId(), "farm-seller", "farm-buyer",
                new SimulationTime(120), 18000000m, currency, 82000000m,
                118000000m, "SALE-2026-001");
        }

        [Fact]
        public void UsesSettledProceedsAndCarriesBothLedgerReferences()
        {
            var settlement = Settlement();
            var report = new RealizedAnimalSaleProfitabilityProjector().Build(
                settlement, null, 5000000m, 250000m, 400000m,
                150000m, 200000m, 100000m);

            Assert.Equal(18000000m, report.RealizedSaleProceeds);
            Assert.Equal(6100000m, report.TotalRecordedCost);
            Assert.Equal(11900000m, report.NetRealizedMargin);
            Assert.Equal(195.08m, report.ReturnOnRecordedCostPercent);
            Assert.Equal(settlement.TransferId, report.TransferId);
            Assert.Equal(settlement.SellerTransactionId, report.SellerFinanceTransactionId);
            Assert.Equal(settlement.BuyerTransactionId, report.BuyerFinanceTransactionId);
            Assert.Equal("SALE-2026-001", report.SaleReferenceCode);
            Assert.Equal("farm-seller", report.SellerFarmId);
        }

        [Fact]
        public void RejectsFeedReportForDifferentAnimalAndCurrency()
        {
            var settlement = Settlement();
            var wrongAnimal = FeedingReport(AnimalId.NewId(), "IDR", 0m);
            Assert.Throws<InvalidOperationException>(() =>
                new RealizedAnimalSaleProfitabilityProjector().Build(
                    settlement, wrongAnimal, 0, 0, 0, 0, 0, 0));

            var wrongCurrency = FeedingReport(settlement.AnimalId, "USD", 100m);
            Assert.Throws<InvalidOperationException>(() =>
                new RealizedAnimalSaleProfitabilityProjector().Build(
                    settlement, wrongCurrency, 0, 0, 0, 0, 0, 0));
        }

        private static AnimalFeedingGrowthReport FeedingReport(AnimalId id, string currency, decimal cost)
        {
            var identity = new AnimalIdentity(id, "cattle", "bali", "farm-seller",
                AnimalSex.Female, default);
            var previous = new AnimalWeightObservation(id, default, 100d);
            var current = new AnimalWeightObservation(id, new SimulationTime(24), 101d);
            var trend = new AnimalGrowthTrendEngine().Assess(identity, previous, current);
            return new AnimalFeedingGrowthReport(id.ToString(), 0, 24, trend, 1, 10d,
                cost, currency, 0, 0d, 0d, 0d, 0d, 0, true, null, null);
        }

        [Fact]
        public void RejectsNegativeCostsAndReturnsNullRoiWhenNoCostsExist()
        {
            var settlement = Settlement();
            var projector = new RealizedAnimalSaleProfitabilityProjector();
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                projector.Build(settlement, null, -1, 0, 0, 0, 0, 0));
            var report = projector.Build(settlement, null, 0, 0, 0, 0, 0, 0);
            Assert.Equal(18000000m, report.NetRealizedMargin);
            Assert.Null(report.ReturnOnRecordedCostPercent);
        }
    }
}