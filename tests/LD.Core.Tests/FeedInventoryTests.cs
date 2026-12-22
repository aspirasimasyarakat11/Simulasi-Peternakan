using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class FeedInventoryTests
    {
        [Fact]
        public void ConsumesRationFromAvailableStock()
        {
            var inventory = new FeedInventory();
            inventory.Receive("hay", 10);
            inventory.Receive("grain", 5);
            var hay = new FeedIngredient("hay", 0.9, 8, 100, 300, 5, 2, 2m);
            var grain = new FeedIngredient("grain", 0.88, 12, 80, 40, 1, 1, 3m);

            inventory.ConsumeRation(new[] { new RationLine(hay, 4), new RationLine(grain, 2) });

            Assert.Equal(6, inventory.GetAvailable("hay"), 6);
            Assert.Equal(3, inventory.GetAvailable("grain"), 6);
        }

        [Fact]
        public void FailedRationConsumptionDoesNotPartiallyChangeInventory()
        {
            var inventory = new FeedInventory();
            inventory.Receive("hay", 10);
            inventory.Receive("grain", 1);
            var hay = new FeedIngredient("hay", 0.9, 8, 100, 300, 5, 2, 2m);
            var grain = new FeedIngredient("grain", 0.88, 12, 80, 40, 1, 1, 3m);

            Assert.Throws<InvalidOperationException>(() => inventory.ConsumeRation(new[] {
                new RationLine(hay, 4), new RationLine(grain, 2)
            }));

            Assert.Equal(10, inventory.GetAvailable("hay"), 6);
            Assert.Equal(1, inventory.GetAvailable("grain"), 6);
        }

        [Fact]
        public void InvalidReceiptDoesNotCreateAnEmptyStockEntry()
        {
            var inventory = new FeedInventory();

            Assert.Throws<ArgumentOutOfRangeException>(() => inventory.Receive("hay", double.NaN));

            Assert.Empty(inventory.Stocks);
            Assert.Equal(0, inventory.GetAvailable("hay"));
        }

        [Fact]
        public void ReceiptOverflowDoesNotCorruptExistingStock()
        {
            var inventory = new FeedInventory();
            inventory.Receive("hay", double.MaxValue);

            Assert.Throws<ArgumentOutOfRangeException>(() => inventory.Receive("hay", double.MaxValue));

            Assert.Equal(double.MaxValue, inventory.GetAvailable("hay"));
        }

        [Fact]
        public void CombinedRationQuantityOverflowIsRejectedBeforeAnyConsumption()
        {
            var inventory = new FeedInventory();
            inventory.Receive("hay", 10);
            inventory.Receive("grain", 10);
            var hay = new FeedIngredient("hay", 0.9, 8, 100, 300, 5, 2, 2m);
            var grain = new FeedIngredient("grain", 0.88, 12, 80, 40, 1, 1, 3m);

            Assert.Throws<ArgumentOutOfRangeException>(() => inventory.ConsumeRation(new[] {
                new RationLine(hay, double.MaxValue),
                new RationLine(hay, double.MaxValue),
                new RationLine(grain, 1)
            }));

            Assert.Equal(10, inventory.GetAvailable("hay"), 6);
            Assert.Equal(10, inventory.GetAvailable("grain"), 6);
        }

        [Fact]
        public void IngredientIdsAreTrimmedConsistently()
        {
            var inventory = new FeedInventory();
            inventory.Receive(" hay ", 4);

            Assert.Equal(4, inventory.GetAvailable("hay"), 6);
            Assert.Equal(4, inventory.GetAvailable(" hay "), 6);
        }
    }
}
