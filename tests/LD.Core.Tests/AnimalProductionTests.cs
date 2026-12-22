using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalProductionTests
    {
        [Fact]
        public void RecordsOutputWithAnimalLotAndStageTraceability()
        {
            var animal = AnimalId.NewId();
            var record = new AnimalProductionRecord(animal, default,
                ProductionOutputType.Milk, 12.5, "litre", 92,
                "milk-lot-001", "early_lactation");

            Assert.Equal(animal, record.AnimalId);
            Assert.Equal(12.5, record.Quantity);
            Assert.Equal("litre", record.UnitCode);
            Assert.Equal("milk-lot-001", record.LotId);
            Assert.Equal("early_lactation", record.ProductionStageCode);
        }

        [Fact]
        public void RejectsInvalidQuantityQualityAndUnit()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new AnimalProductionRecord(AnimalId.NewId(), default, ProductionOutputType.Egg, 0, "piece"));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new AnimalProductionRecord(AnimalId.NewId(), default, ProductionOutputType.Egg, 1, "piece", 101));
            Assert.Throws<ArgumentException>(() =>
                new AnimalProductionRecord(AnimalId.NewId(), default, ProductionOutputType.Egg, 1, " "));
        }
    }
}