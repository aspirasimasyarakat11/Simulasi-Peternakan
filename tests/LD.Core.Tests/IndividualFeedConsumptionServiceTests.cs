using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class IndividualFeedConsumptionServiceTests
    {
        private static FeedIngredient Hay(decimal cost = 2m) =>
            new FeedIngredient("hay", 0.9, 8, 100, 300, 5, 2, cost);

        private static FeedIngredient Grain(decimal cost = 3m) =>
            new FeedIngredient("grain", 0.88, 12, 80, 40, 1, 1, cost);

        [Fact]
        public void RecordsIndividualFeedingConsumesStockAndBooksCost()
        {
            var inventory = new FeedInventory();
            inventory.Receive("hay", 10);
            inventory.Receive("grain", 5);
            var finances = new FarmFinanceLedger("IDR", 1000m, new SimulationTime(0));
            var service = new IndividualFeedConsumptionService();

            var record = service.RecordFeeding("cow-001", new SimulationTime(24),
                new[] { new RationLine(Hay(), 4), new RationLine(Grain(), 2) },
                inventory, finances, "feed-cow-001-day-1");

            Assert.Equal("cow-001", record.AnimalId);
            Assert.Equal(6, record.TotalQuantityKgAsFed, 6);
            Assert.Equal(14m, record.TotalCost);
            Assert.Equal(986m, finances.Balance);
            Assert.Equal(FinanceTransactionType.OperatingCost, finances.Transactions[1].Type);
            Assert.Equal(6, inventory.GetAvailable("hay"), 6);
            Assert.Equal(3, inventory.GetAvailable("grain"), 6);
        }

        [Fact]
        public void InsufficientStockLeavesMoneyAndAllStockUnchanged()
        {
            var inventory = new FeedInventory();
            inventory.Receive("hay", 10);
            inventory.Receive("grain", 1);
            var finances = new FarmFinanceLedger("IDR", 1000m, default);
            var service = new IndividualFeedConsumptionService();

            Assert.Throws<InvalidOperationException>(() => service.RecordFeeding("cow-001", default,
                new[] { new RationLine(Hay(), 4), new RationLine(Grain(), 2) },
                inventory, finances, "feed-001"));

            Assert.Equal(1000m, finances.Balance);
            Assert.Single(finances.Transactions);
            Assert.Equal(10, inventory.GetAvailable("hay"), 6);
            Assert.Equal(1, inventory.GetAvailable("grain"), 6);
        }

        [Fact]
        public void InsufficientFundsLeavesInventoryUnchanged()
        {
            var inventory = new FeedInventory();
            inventory.Receive("hay", 10);
            var finances = new FarmFinanceLedger("IDR", 1m, default);
            var service = new IndividualFeedConsumptionService();

            Assert.Throws<InvalidOperationException>(() => service.RecordFeeding("cow-001", default,
                new[] { new RationLine(Hay(), 2) }, inventory, finances, "feed-002"));

            Assert.Equal(1m, finances.Balance);
            Assert.Equal(10, inventory.GetAvailable("hay"), 6);
        }

        [Fact]
        public void EmptyOrZeroQuantityFeedingIsRejected()
        {
            var inventory = new FeedInventory();
            var finances = new FarmFinanceLedger("IDR", 100m, default);
            var service = new IndividualFeedConsumptionService();

            Assert.Throws<ArgumentException>(() => service.RecordFeeding("cow-001", default,
                Array.Empty<RationLine>(), inventory, finances, "feed-003"));
            Assert.Throws<ArgumentException>(() => service.RecordFeeding("cow-001", default,
                new[] { new RationLine(Hay(), 0) }, inventory, finances, "feed-004"));
        }

        [Fact]
        public void ZeroCostFeedDoesNotCreateInvalidZeroValueFinanceTransaction()
        {
            var inventory = new FeedInventory();
            inventory.Receive("hay", 2);
            var finances = new FarmFinanceLedger("IDR", 100m, default);
            var service = new IndividualFeedConsumptionService();

            var record = service.RecordFeeding("cow-001", default,
                new[] { new RationLine(Hay(0m), 1) }, inventory, finances, "feed-005");

            Assert.Equal(0m, record.TotalCost);
            Assert.Single(finances.Transactions); // Opening balance only; zero-cost feed adds no transaction.
            Assert.Equal(1, inventory.GetAvailable("hay"), 6);
        }

        [Fact]
        public void DuplicateReferenceDoesNotConsumeFeed()
        {
            var inventory = new FeedInventory();
            inventory.Receive("hay", 4);
            var finances = new FarmFinanceLedger("IDR", 100m, default);
            var service = new IndividualFeedConsumptionService();
            service.RecordFeeding("cow-001", default, new[] { new RationLine(Hay(), 1) },
                inventory, finances, "feed-006");

            Assert.Throws<InvalidOperationException>(() => service.RecordFeeding("cow-002", default,
                new[] { new RationLine(Hay(), 1) }, inventory, finances, "feed-006"));

            Assert.Equal(3, inventory.GetAvailable("hay"), 6);
            Assert.Equal(98m, finances.Balance);
        }
    }
}
