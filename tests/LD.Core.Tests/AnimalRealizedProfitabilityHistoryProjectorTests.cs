using System;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalRealizedProfitabilityHistoryProjectorTests
    {
        [Fact]
        public void CalculatesMarginFromSaleFeedAndTreatmentEventsInOwnershipWindow()
        {
            var animal = AnimalId.NewId();
            var sale = Settlement(animal, 240);
            var feed = new[]
            {
                Feed(animal, "farm-a", 30, 100000m, "F-1"),
                Feed(animal, "farm-a", 120, 250000m, "F-2"),
                Feed(animal, "farm-a", 241, 900000m, "F-after-sale")
            };
            var care = new[]
            {
                Treatment(animal, 80, 150000m),
                Treatment(animal, 241, 500000m)
            };

            var report = new AnimalRealizedProfitabilityHistoryProjector().Build(
                sale, 24, feed, care, 5000000m);

            Assert.Equal(18000000m, report.RealizedSaleProceeds);
            Assert.Equal(5000000m, report.AcquisitionCost);
            Assert.Equal(350000m, report.FeedCost);
            Assert.Equal(150000m, report.VeterinaryCost);
            Assert.Equal(5500000m, report.TotalDirectRecordedCost);
            Assert.Equal(12500000m, report.NetRealizedMarginBeforeSharedCosts);
            Assert.Equal(2, report.FeedingEventCount);
            Assert.Equal(1, report.VeterinaryEventCount);
            Assert.Equal(24, report.OwnershipStartHour);
            Assert.Equal(240, report.SaleHour);
        }

        [Fact]
        public void RejectsFeedEventsFromAnotherFarmInsideOwnershipWindow()
        {
            var animal = AnimalId.NewId();
            Assert.Throws<InvalidOperationException>(() =>
                new AnimalRealizedProfitabilityHistoryProjector().Build(
                    Settlement(animal, 100), 0,
                    new[] { Feed(animal, "wrong-farm", 50, 100m, "bad") },
                    Array.Empty<AnimalTreatmentRecord>(), 0m));
        }

        [Fact]
        public void RejectsDuplicateFeedEventsAndCurrencyMismatch()
        {
            var animal = AnimalId.NewId();
            var item = Feed(animal, "farm-a", 50, 100m, "same");
            var projector = new AnimalRealizedProfitabilityHistoryProjector();
            Assert.Throws<InvalidOperationException>(() =>
                projector.Build(Settlement(animal, 100), 0, new[] { item, item },
                    Array.Empty<AnimalTreatmentRecord>(), 0m));
            Assert.Throws<InvalidOperationException>(() =>
                projector.Build(Settlement(animal, 100, "USD"), 0,
                    new[] { Feed(animal, "farm-a", 50, 100m, "usd", "IDR") },
                    Array.Empty<AnimalTreatmentRecord>(), 0m));
        }

        private static PersistedAnimalSaleSettlement Settlement(AnimalId animal, long hour, string currency = "IDR") =>
            new PersistedAnimalSaleSettlement(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                animal, "farm-a", "farm-b", new SimulationTime(hour), 18000000m,
                currency, 82000000m, 118000000m, "SALE-HISTORY-1");

        private static AnimalFeedConsumptionSummary Feed(AnimalId animal, string farm, long hour,
            decimal cost, string id, string currency = "IDR") =>
            new AnimalFeedConsumptionSummary(id, farm, animal.ToString(), hour, 5d,
                cost, currency, "REF-" + id, DateTimeOffset.UtcNow);

        private static AnimalTreatmentRecord Treatment(AnimalId animal, long hour, decimal cost) =>
            new AnimalTreatmentRecord(Guid.NewGuid(), animal, new SimulationTime(hour),
                "routine-care", "Recorded animal care", cost, "IDR");
    }
}