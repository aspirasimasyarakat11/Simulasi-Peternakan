using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class DairyMilkRecordingServiceTests
    {
        [Fact]
        public void RecordsMeasuredMilkAgainstIndividualCowAndTraceableLot()
        {
            var cow = new AnimalIdentity(AnimalId.NewId(), "cattle", "holstein", "farm-1",
                AnimalSex.Female, new SimulationTime(0));
            var ledger = new AnimalProductionLedger(cow.Id);
            var service = new DairyMilkRecordingService();

            var record = service.RecordMeasuredMilk(cow, ledger,
                new SimulationTime(24L * 100), new SimulationTime(24L * 120),
                2, 18.5, 95, "tank-lot-2026-001");

            Assert.Equal(ProductionOutputType.Milk, record.OutputType);
            Assert.Equal(18.5, record.Quantity);
            Assert.Equal("litre", record.UnitCode);
            Assert.Equal("tank-lot-2026-001", record.LotId);
            Assert.Equal("dairy_lactation_2", record.ProductionStageCode);
            Assert.Single(ledger.Records);
        }

        [Fact]
        public void RejectsMaleOrNonCattleAndMismatchedLedger()
        {
            var male = new AnimalIdentity(AnimalId.NewId(), "cattle", "holstein", "farm-1",
                AnimalSex.Male, default);
            var femaleGoat = new AnimalIdentity(AnimalId.NewId(), "goat", "saanen", "farm-1",
                AnimalSex.Female, default);
            var service = new DairyMilkRecordingService();

            Assert.Throws<InvalidOperationException>(() => service.RecordMeasuredMilk(
                male, new AnimalProductionLedger(male.Id), default, new SimulationTime(24),
                1, 1, 90, "lot-1"));
            Assert.Throws<InvalidOperationException>(() => service.RecordMeasuredMilk(
                femaleGoat, new AnimalProductionLedger(femaleGoat.Id), default, new SimulationTime(24),
                1, 1, 90, "lot-2"));
            Assert.Throws<InvalidOperationException>(() => service.RecordMeasuredMilk(
                male, new AnimalProductionLedger(AnimalId.NewId()), default, new SimulationTime(24),
                1, 1, 90, "lot-3"));
        }

        [Fact]
        public void RejectsInvalidMeasurementAndMissingLot()
        {
            var cow = new AnimalIdentity(AnimalId.NewId(), "cattle", "holstein", "farm-1",
                AnimalSex.Female, default);
            var ledger = new AnimalProductionLedger(cow.Id);
            var service = new DairyMilkRecordingService();

            Assert.Throws<ArgumentOutOfRangeException>(() => service.RecordMeasuredMilk(
                cow, ledger, default, new SimulationTime(24), 1, 0, 90, "lot"));
            Assert.Throws<ArgumentException>(() => service.RecordMeasuredMilk(
                cow, ledger, default, new SimulationTime(24), 1, 1, 90, " "));
            Assert.Throws<ArgumentException>(() => service.RecordMeasuredMilk(
                cow, ledger, new SimulationTime(48), new SimulationTime(24), 1, 1, 90, "lot"));
        }
    }
}