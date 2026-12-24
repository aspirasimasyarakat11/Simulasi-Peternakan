using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SmallRuminantProductionServiceTests
    {
        [Fact]
        public void RecordsMeasuredGoatMilkByIndividualAndLot()
        {
            var goat = new AnimalIdentity(AnimalId.NewId(), "goat", "peranakan-etawah",
                "farm-1", AnimalSex.Female, default);
            var ledger = new AnimalProductionLedger(goat.Id);

            var record = new GoatMilkRecordingService().RecordMeasuredMilk(
                goat, ledger, new SimulationTime(24), 1.2, 90,
                "goat-milk-lot-01", "lactation-1");

            Assert.Equal(ProductionOutputType.Milk, record.OutputType);
            Assert.Equal(1.2, record.Quantity);
            Assert.Equal("goat-milk-lot-01", record.LotId);
            Assert.Single(ledger.Records);
        }

        [Fact]
        public void RecordsMeasuredGoatMilkWithKiddingAndLactationTraceability()
        {
            var goat = new AnimalIdentity(AnimalId.NewId(), "goat", "sapera",
                "farm-1", AnimalSex.Female, new SimulationTime(10));
            var ledger = new AnimalProductionLedger(goat.Id);
            var record = new GoatMilkRecordingService().RecordMeasuredMilk(
                goat, ledger, new SimulationTime(10), new SimulationTime(34),
                2, 1.35, 92, "sapera-lot-02", "Morning milking");

            Assert.Equal(ProductionOutputType.Milk, record.OutputType);
            Assert.Equal(1.35, record.Quantity);
            Assert.Equal("litre", record.UnitCode);
            Assert.Equal(92, record.QualityScore);
            Assert.Equal("sapera-lot-02", record.LotId);
            Assert.Equal("goat_lactation_2", record.ProductionStageCode);
            Assert.Equal("Morning milking", record.Notes);
        }

        [Fact]
        public void RejectsGoatMilkMeasurementsBeforeKiddingOrWithInvalidLactationAndQuality()
        {
            var goat = new AnimalIdentity(AnimalId.NewId(), "goat", "sapera",
                "farm-1", AnimalSex.Female, new SimulationTime(10));
            var ledger = new AnimalProductionLedger(goat.Id);
            var service = new GoatMilkRecordingService();
            Assert.Throws<System.ArgumentException>(() => service.RecordMeasuredMilk(
                goat, ledger, new SimulationTime(20), new SimulationTime(19),
                1, 1, 90, "lot-1"));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => service.RecordMeasuredMilk(
                goat, ledger, new SimulationTime(10), new SimulationTime(20),
                0, 1, 90, "lot-1"));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => service.RecordMeasuredMilk(
                goat, ledger, new SimulationTime(10), new SimulationTime(20),
                1, 1, 101, "lot-1"));
            Assert.Empty(ledger.Records);
        }

        [Fact]
        public void RecordsMeasuredSheepFleeceByIndividualAndLot()
        {
            var sheep = new AnimalIdentity(AnimalId.NewId(), "sheep", "merino",
                "farm-1", AnimalSex.Male, default);
            var ledger = new AnimalProductionLedger(sheep.Id);

            var record = new SheepWoolRecordingService().RecordShearing(
                sheep, ledger, new SimulationTime(24), 4.8, 92,
                "fleece-lot-01", "fine-wool", "Staple length checked; clean fleece.");

            Assert.Equal(ProductionOutputType.Wool, record.OutputType);
            Assert.Equal(4.8, record.Quantity);
            Assert.Equal("kg", record.UnitCode);
            Assert.Equal("fine-wool", record.ProductionStageCode);
            Assert.Equal("Staple length checked; clean fleece.", record.Notes);
            Assert.Single(ledger.Records);
        }

        [Fact]
        public void RejectsWrongSpeciesAndMismatchedProductionLedger()
        {
            var cattle = new AnimalIdentity(AnimalId.NewId(), "cattle", "bali",
                "farm-1", AnimalSex.Female, default);
            var sheep = new AnimalIdentity(AnimalId.NewId(), "sheep", "garut",
                "farm-1", AnimalSex.Male, default);

            Assert.Throws<System.InvalidOperationException>(() =>
                new GoatMilkRecordingService().RecordMeasuredMilk(
                    cattle, new AnimalProductionLedger(cattle.Id), default,
                    1, 90, "lot", "stage"));
            Assert.Throws<System.InvalidOperationException>(() =>
                new SheepWoolRecordingService().RecordShearing(
                    sheep, new AnimalProductionLedger(AnimalId.NewId()), default,
                    1, 90, "lot", "wool"));
        }
    }
}