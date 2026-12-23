using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class GoatMilkRecordingServiceTests
    {
        private static AnimalIdentity Doe() =>
            new AnimalIdentity(AnimalId.NewId(), "goat", "sapera", "farm-1",
                AnimalSex.Female, new SimulationTime(100));

        [Fact]
        public void RecordsMeasuredMilkToIndividualTraceableLedger()
        {
            var doe = Doe();
            var ledger = new AnimalProductionLedger(doe.Id);
            var record = new GoatMilkRecordingService().RecordMeasuredMilk(
                doe, ledger, new SimulationTime(100), new SimulationTime(124),
                2, 1.35, 92, "sapera-milk-2026-0001", "Morning milking");

            Assert.Same(record, ledger.Records[0]);
            Assert.Equal(ProductionOutputType.Milk, record.OutputType);
            Assert.Equal(1.35, record.Quantity);
            Assert.Equal("litre", record.UnitCode);
            Assert.Equal(92, record.QualityScore);
            Assert.Equal("sapera-milk-2026-0001", record.LotId);
            Assert.Equal("goat_lactation_2", record.ProductionStageCode);
            Assert.Equal(1.35, ledger.TotalQuantity(ProductionOutputType.Milk, "litre"));
        }

        [Fact]
        public void RejectsWrongSpeciesSexAndForeignLedger()
        {
            var service = new GoatMilkRecordingService();
            var doe = Doe();
            var time = new SimulationTime(100);
            Assert.Throws<InvalidOperationException>(() => service.RecordMeasuredMilk(
                new AnimalIdentity(AnimalId.NewId(), "cattle", "holstein", "farm-1",
                    AnimalSex.Female, time),
                new AnimalProductionLedger(doe.Id), time, time, 1, 1, 90, "lot-1"));
            Assert.Throws<InvalidOperationException>(() => service.RecordMeasuredMilk(
                new AnimalIdentity(AnimalId.NewId(), "goat", "sapera", "farm-1",
                    AnimalSex.Male, time),
                new AnimalProductionLedger(doe.Id), time, time, 1, 1, 90, "lot-1"));
            Assert.Throws<InvalidOperationException>(() => service.RecordMeasuredMilk(
                doe, new AnimalProductionLedger(AnimalId.NewId()), time, time,
                1, 1, 90, "lot-1"));
        }

        [Fact]
        public void RejectsInvalidLactationChronologyQuantityAndLot()
        {
            var service = new GoatMilkRecordingService();
            var doe = Doe();
            var ledger = new AnimalProductionLedger(doe.Id);
            var time = new SimulationTime(100);

            Assert.Throws<ArgumentException>(() => service.RecordMeasuredMilk(
                doe, ledger, time, new SimulationTime(99), 1, 1, 90, "lot-1"));
            Assert.Throws<ArgumentOutOfRangeException>(() => service.RecordMeasuredMilk(
                doe, ledger, time, time, 0, 1, 90, "lot-1"));
            Assert.Throws<ArgumentOutOfRangeException>(() => service.RecordMeasuredMilk(
                doe, ledger, time, time, 1, 0, 90, "lot-1"));
            Assert.Throws<ArgumentException>(() => service.RecordMeasuredMilk(
                doe, ledger, time, time, 1, 1, 90, " "));
            Assert.Empty(ledger.Records);
        }

        [Fact]
        public void RejectsQualityScoresOutsideZeroToOneHundred()
        {
            var service = new GoatMilkRecordingService();
            var doe = Doe();
            var ledger = new AnimalProductionLedger(doe.Id);
            var time = new SimulationTime(100);
            Assert.Throws<ArgumentOutOfRangeException>(() => service.RecordMeasuredMilk(
                doe, ledger, time, time, 1, 1, 101, "lot-1"));
            Assert.Empty(ledger.Records);
        }
    }
}
