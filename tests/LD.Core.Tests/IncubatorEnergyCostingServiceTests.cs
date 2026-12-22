using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class IncubatorEnergyCostingServiceTests
    {
        private static IncubatorEquipment CreateEquipment(double watts = 1000d)
        {
            return new IncubatorEquipment("INC-01", 120, watts, 500, 100d, default);
        }

        [Fact]
        public void BillsIncrementalRatedLoadEnergyAndReturnsPersistentCursor()
        {
            var equipment = CreateEquipment();
            equipment.Start(default);
            equipment.Stop(new SimulationTime(10));
            var ledger = new FarmFinanceLedger("IDR", 100000m, default);

            var result = new IncubatorEnergyCostingService().Bill(
                equipment, ledger, new SimulationTime(10), 0, 1444.50m, "inc-01-bill-001");

            Assert.Equal(10, result.BilledOperatingHours);
            Assert.Equal(10m, result.EstimatedEnergyKwh);
            Assert.Equal(14445m, result.Cost);
            Assert.Equal(10, result.NewBilledOperatingHoursCursor);
            Assert.Equal(85555m, ledger.Balance);
            Assert.Equal(FinanceTransactionType.OperatingCost, result.Transaction.Type);
        }

        [Fact]
        public void SecondBillingOnlyChargesNewOperatingHours()
        {
            var equipment = CreateEquipment();
            equipment.Start(default);
            equipment.Stop(new SimulationTime(5));
            var service = new IncubatorEnergyCostingService();
            var ledger = new FarmFinanceLedger("IDR", 100000m, default);
            var first = service.Bill(equipment, ledger, new SimulationTime(5), 0, 1000m, "bill-1");

            equipment.Start(new SimulationTime(5));
            equipment.Stop(new SimulationTime(8));
            var second = service.Bill(equipment, ledger, new SimulationTime(8),
                first.NewBilledOperatingHoursCursor, 1000m, "bill-2");

            Assert.Equal(5m, first.EstimatedEnergyKwh);
            Assert.Equal(3m, second.EstimatedEnergyKwh);
            Assert.Equal(8000m, first.Cost + second.Cost);
            Assert.Equal(8, second.NewBilledOperatingHoursCursor);
        }

        [Fact]
        public void DoesNotCreateTransactionWhenThereIsNoNewUsage()
        {
            var equipment = CreateEquipment();
            var ledger = new FarmFinanceLedger("IDR", 1000m, default);
            var result = new IncubatorEnergyCostingService().Bill(
                equipment, ledger, default, 0, 1500m, "zero-usage");

            Assert.Equal(0m, result.Cost);
            Assert.Null(result.Transaction);
            Assert.Empty(ledger.Transactions);
        }

        [Fact]
        public void RejectsCursorAheadOfEquipmentUsageAndNegativeTariff()
        {
            var equipment = CreateEquipment();
            var service = new IncubatorEnergyCostingService();
            var ledger = new FarmFinanceLedger("IDR", 1000m, default);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                service.Bill(equipment, ledger, default, 1, 1000m, "bad-cursor"));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                service.Bill(equipment, ledger, default, 0, -1m, "bad-tariff"));
        }

        [Fact]
        public void InsufficientFundsDoesNotAdvanceTheReturnedCursor()
        {
            var equipment = CreateEquipment();
            equipment.Start(default);
            equipment.Stop(new SimulationTime(2));
            var ledger = new FarmFinanceLedger("IDR", 1m, default);

            Assert.Throws<InvalidOperationException>(() =>
                new IncubatorEnergyCostingService().Bill(
                    equipment, ledger, new SimulationTime(2), 0, 1000m, "too-expensive"));
            Assert.Equal(1m, ledger.Balance);
        }
    }
}