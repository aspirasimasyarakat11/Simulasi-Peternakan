using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalProductionClassificationTests
    {
        [Fact]
        public void PreservesExplicitClassificationAndProvenance()
        {
            var animalId = AnimalId.NewId();
            var classification = new AnimalProductionClassification(animalId,
                " adult ", " lactating ", 120, "farm-record-42", "farm-manager");

            Assert.Equal(animalId, classification.AnimalId);
            Assert.Equal("adult", classification.AnimalClass);
            Assert.Equal("lactating", classification.ProductionStage);
            Assert.Equal(120, classification.EffectiveSimulationHour);
            Assert.Equal("farm-record-42", classification.SourceReference);
            Assert.Equal("farm-manager", classification.RecordedBy);
        }

        [Theory]
        [InlineData("", "adult", "record", "manager")]
        [InlineData("adult", " ", "record", "manager")]
        [InlineData("adult", "lactating", "", "manager")]
        [InlineData("adult", "lactating", "record", " ")]
        public void RejectsMissingClassificationOrProvenance(string animalClass,
            string stage, string source, string recordedBy)
        {
            Assert.Throws<ArgumentException>(() => new AnimalProductionClassification(
                AnimalId.NewId(), animalClass, stage, 0, source, recordedBy));
        }

        [Fact]
        public void RejectsNegativeEffectiveHour()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new AnimalProductionClassification(AnimalId.NewId(), "adult",
                    "maintenance", -1, "record", "manager"));
        }
    }
}
