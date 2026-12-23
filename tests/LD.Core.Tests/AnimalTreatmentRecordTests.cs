using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalTreatmentRecordTests
    {
        [Fact]
        public void NormalizesCodesAndCurrencyAndPreservesCost()
        {
            var animalId = AnimalId.NewId();
            var record = new AnimalTreatmentRecord(animalId, new SimulationTime(120),
                "  VET-CONSULT  ", "Farm veterinary consultation", 125000m, "idr",
                "Clinical examination", "Local veterinarian", "follow-up", "Recheck next visit");

            Assert.Equal("vet-consult", record.TreatmentCode);
            Assert.Equal("IDR", record.CurrencyCode);
            Assert.Equal(125000m, record.Cost);
            Assert.Equal(animalId, record.AnimalId);
        }

        [Fact]
        public void RejectsNegativeCostAndMalformedCurrency()
        {
            var animalId = AnimalId.NewId();
            Assert.Throws<ArgumentOutOfRangeException>(() => new AnimalTreatmentRecord(
                animalId, new SimulationTime(0), "visit", "Veterinary visit", -1m, "IDR"));
            Assert.Throws<ArgumentException>(() => new AnimalTreatmentRecord(
                animalId, new SimulationTime(0), "visit", "Veterinary visit", 1m, "ID1"));
        }

        [Fact]
        public void AllowsZeroCostAndOptionalServiceDetails()
        {
            var record = new AnimalTreatmentRecord(AnimalId.NewId(), new SimulationTime(1),
                "routine-check", "Routine check", 0m, "IDR");
            Assert.Equal(0m, record.Cost);
            Assert.Null(record.MedicationOrService);
        }
    }
}