using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalTradeServiceTests
    {
        [Fact]
        public void SaleSettlesBothCashLedgersAndTransfersAnimalOwnership()
        {
            var animal = new AnimalIdentity(AnimalId.NewId(), "cattle", "bali", "farm-a",
                AnimalSex.Female, default);
            var ownership = new AnimalOwnershipLedger();
            ownership.RegisterInitialOwner(animal.Id, "farm-a", default);
            var seller = new FarmFinanceLedger("IDR", 1000m, default);
            var buyer = new FarmFinanceLedger("IDR", 5000m, default);

            var trade = new AnimalTradeService().ExecuteSale(animal,
                AnimalLifecycleStatus.Alive, "farm-a", "farm-b", 2000m,
                new SimulationTime(24), seller, buyer, ownership, "trade-001");

            Assert.Equal(3000m, seller.Balance);
            Assert.Equal(3000m, buyer.Balance);
            Assert.Equal("farm-b", trade.BuyerFarmId);
            Assert.Equal(2000m, trade.SalePrice);
            Assert.True(ownership.TryGetCurrentOwner(animal.Id, out var owner));
            Assert.Equal("farm-b", owner);
            Assert.Equal("farm-a", animal.FarmId);
            Assert.Equal(FinanceTransactionType.AnimalSale, seller.Transactions[1].Type);
            Assert.Equal(FinanceTransactionType.AnimalPurchase, buyer.Transactions[1].Type);
            Assert.Single(ownership.History);
        }

        [Fact]
        public void InsufficientBuyerFundsDoNotChangeCashOrOwnership()
        {
            var animal = new AnimalIdentity(AnimalId.NewId(), "horse", "thoroughbred", "farm-a",
                AnimalSex.Male, default);
            var ownership = new AnimalOwnershipLedger();
            ownership.RegisterInitialOwner(animal.Id, "farm-a", default);
            var seller = new FarmFinanceLedger("IDR", 100m, default);
            var buyer = new FarmFinanceLedger("IDR", 500m, default);

            Assert.Throws<System.InvalidOperationException>(() =>
                new AnimalTradeService().ExecuteSale(animal, AnimalLifecycleStatus.Alive,
                    "farm-a", "farm-b", 1000m, new SimulationTime(24),
                    seller, buyer, ownership, "trade-002"));

            Assert.Equal(100m, seller.Balance);
            Assert.Equal(500m, buyer.Balance);
            Assert.True(ownership.TryGetCurrentOwner(animal.Id, out var owner));
            Assert.Equal("farm-a", owner);
            Assert.Empty(ownership.History);
        }

        [Fact]
        public void RejectsDeadAnimalsAndNonOwners()
        {
            var animal = new AnimalIdentity(AnimalId.NewId(), "pig", "bali-local", "farm-a",
                AnimalSex.Female, default);
            var ownership = new AnimalOwnershipLedger();
            ownership.RegisterInitialOwner(animal.Id, "farm-a", default);
            var seller = new FarmFinanceLedger("IDR", 1000m, default);
            var buyer = new FarmFinanceLedger("IDR", 1000m, default);
            var service = new AnimalTradeService();

            Assert.Throws<System.InvalidOperationException>(() => service.ExecuteSale(animal,
                AnimalLifecycleStatus.Deceased, "farm-a", "farm-b", 500m,
                new SimulationTime(24), seller, buyer, ownership, "trade-003"));
            Assert.Throws<System.InvalidOperationException>(() => service.ExecuteSale(animal,
                AnimalLifecycleStatus.Alive, "farm-c", "farm-b", 500m,
                new SimulationTime(24), seller, buyer, ownership, "trade-004"));
        }

        [Fact]
        public void SuccessfulSaleMarksAnimalLifecycleAsSold()
        {
            var animal = new AnimalIdentity(AnimalId.NewId(), "goat", "boer", "farm-a",
                AnimalSex.Female, default);
            var lifecycle = new AnimalLifecycle();
            var ownership = new AnimalOwnershipLedger();
            ownership.RegisterInitialOwner(animal.Id, "farm-a", default);
            var seller = new FarmFinanceLedger("IDR", 100m, default);
            var buyer = new FarmFinanceLedger("IDR", 1000m, default);

            new AnimalTradeService().ExecuteSale(animal, lifecycle,
                "farm-a", "farm-b", 500m, new SimulationTime(24),
                seller, buyer, ownership, "trade-lifecycle-001");

            Assert.Equal(AnimalLifecycleStatus.Sold, lifecycle.Status);
            Assert.Equal("farm-b", GetOwner(ownership, animal.Id));
        }

        private static string GetOwner(AnimalOwnershipLedger ownership, AnimalId animalId)
        {
            Assert.True(ownership.TryGetCurrentOwner(animalId, out var owner));
            return owner;
        }
    }
}