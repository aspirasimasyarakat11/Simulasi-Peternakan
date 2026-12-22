using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalProductionLedgerTests
    {
        [Fact]
        public void AggregatesOnlyMatchingOutputAndUnit()
        {
            var animal = AnimalId.NewId();
            var ledger = new AnimalProductionLedger(animal);
            ledger.Append(new AnimalProductionRecord(animal, default, ProductionOutputType.Milk, 4, "litre"));
            ledger.Append(new AnimalProductionRecord(animal, default, ProductionOutputType.Milk, 6, "litre"));
            ledger.Append(new AnimalProductionRecord(animal, default, ProductionOutputType.Milk, 2, "kg"));

            Assert.Equal(10, ledger.TotalQuantity(ProductionOutputType.Milk, "litre"));
            Assert.Equal(2, ledger.TotalQuantity(ProductionOutputType.Milk, "kg"));
            Assert.Equal(3, ledger.Records.Count);
        }

        [Fact]
        public void RejectsRecordForAnotherAnimal()
        {
            var ledger = new AnimalProductionLedger(AnimalId.NewId());
            var record = new AnimalProductionRecord(AnimalId.NewId(), default, ProductionOutputType.Wool, 1, "kg");
            Assert.Throws<InvalidOperationException>(() => ledger.Append(record));
        }
    }
}