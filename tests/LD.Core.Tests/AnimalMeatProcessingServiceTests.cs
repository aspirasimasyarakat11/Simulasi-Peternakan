using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalMeatProcessingServiceTests
    {
        [Theory]
        [InlineData("pig", "duroc")]
        [InlineData("chicken", "cornish-cross")]
        [InlineData("cattle", "bali")]
        [InlineData("duck", "pekin")]
        [InlineData("goat", "boer")]
        [InlineData("sheep", "suffolk")]
        public void RecordsMeasuredCarcassAndClosesIndividualLifecycle(string species, string breed)
        {
            var animal = new AnimalIdentity(AnimalId.NewId(), species, breed,
                "farm-1", AnimalSex.Male, default);
            var lifecycle = new AnimalLifecycle();
            var ledger = new AnimalProductionLedger(animal.Id);

            var result = new AnimalMeatProcessingService().Process(
                animal, lifecycle, ledger, new SimulationTime(24),
                100, 52, 92, "carcass-lot-001");

            Assert.Equal(ProductionOutputType.Meat, result.ProductionRecord.OutputType);
            Assert.Equal(52, result.CarcassWeightKg);
            Assert.Equal(52, result.DressingPercentage);
            Assert.Equal("carcass-lot-001", result.ProductionRecord.LotId);
            Assert.Equal(AnimalLifecycleStatus.Deceased, lifecycle.Status);
            Assert.Single(ledger.Records);
        }

        [Fact]
        public void RejectsHorseMeatAndInvalidCarcassWeightsWithoutChangingLifecycle()
        {
            var horse = new AnimalIdentity(AnimalId.NewId(), "horse", "thoroughbred",
                "farm-1", AnimalSex.Male, default);
            var lifecycle = new AnimalLifecycle();
            var ledger = new AnimalProductionLedger(horse.Id);
            var service = new AnimalMeatProcessingService();

            Assert.Throws<System.InvalidOperationException>(() => service.Process(
                horse, lifecycle, ledger, new SimulationTime(24), 500, 250, 90, "horse-lot"));
            Assert.Equal(AnimalLifecycleStatus.Alive, lifecycle.Status);

            var pig = new AnimalIdentity(AnimalId.NewId(), "pig", "duroc",
                "farm-1", AnimalSex.Male, default);
            var pigLifecycle = new AnimalLifecycle();
            Assert.Throws<System.ArgumentOutOfRangeException>(() => service.Process(
                pig, pigLifecycle, new AnimalProductionLedger(pig.Id),
                new SimulationTime(24), 100, 110, 90, "pig-lot"));
            Assert.Equal(AnimalLifecycleStatus.Alive, pigLifecycle.Status);
        }

        [Fact]
        public void CannotProcessAnAnimalTwice()
        {
            var pig = new AnimalIdentity(AnimalId.NewId(), "pig", "duroc",
                "farm-1", AnimalSex.Male, default);
            var lifecycle = new AnimalLifecycle();
            var ledger = new AnimalProductionLedger(pig.Id);
            var service = new AnimalMeatProcessingService();

            service.Process(pig, lifecycle, ledger, new SimulationTime(24),
                100, 50, 90, "pig-lot-01");
            Assert.Throws<System.InvalidOperationException>(() => service.Process(
                pig, lifecycle, ledger, new SimulationTime(48), 100, 50, 90, "pig-lot-02"));
            Assert.Single(ledger.Records);
        }
    }
}