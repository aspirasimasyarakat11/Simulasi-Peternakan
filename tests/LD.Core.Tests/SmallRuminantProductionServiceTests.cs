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
        public void RecordsMeasuredSheepFleeceByIndividualAndLot()
        {
            var sheep = new AnimalIdentity(AnimalId.NewId(), "sheep", "merino",
                "farm-1", AnimalSex.Male, default);
            var ledger = new AnimalProductionLedger(sheep.Id);

            var record = new SheepWoolRecordingService().RecordShearing(
                sheep, ledger, new SimulationTime(24), 4.8, 92,
                "fleece-lot-01", "fine-wool");

            Assert.Equal(ProductionOutputType.Wool, record.OutputType);
            Assert.Equal(4.8, record.Quantity);
            Assert.Equal("kg", record.UnitCode);
            Assert.Equal("fine-wool", record.ProductionStageCode);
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