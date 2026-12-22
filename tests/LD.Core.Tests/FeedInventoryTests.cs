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
    }
}
