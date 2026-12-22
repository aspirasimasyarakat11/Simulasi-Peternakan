using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class MammalianBirthServiceTests
    {
        private static GenotypeProfile Genotype(AnimalIdentity animal) =>
            new GenotypeProfile(animal.Id, animal.SpeciesCode, new[]
            {
                new LocusGenotype("coat", "black", "red"),
                new LocusGenotype("horn", "polled", "horned")
            });

        [Fact]
        public void CattleDeliveryCreatesIndividualCalvesWithParentageAndInheritedGenotypes()
        {
            var dam = new AnimalIdentity(AnimalId.NewId(), "cattle", "Brahman", "farm-1",
                AnimalSex.Female, new SimulationTime(0));
            var sire = new AnimalIdentity(AnimalId.NewId(), "cattle", "Angus", "farm-1",
                AnimalSex.Male, new SimulationTime(0));
            var cycle = new ReproductiveCycle(Guid.NewGuid(), dam.Id, "cattle",
                ReproductiveCycleType.Gestation, new SimulationTime(100), 283L * 24, 1, 1, sire.Id);

            var birth = new MammalianBirthService().Deliver(cycle, dam, Genotype(dam), sire,
                Genotype(sire), "Brahman-Angus-Cross", new[] { AnimalSex.Female },
                new SimulationTime(100 + 283L * 24), new SeededAlleleRandomSource(1234));

            Assert.Single(birth.Offspring);
            Assert.Single(birth.OffspringGenotypes);
            var calf = birth.Offspring[0];
            Assert.Equal("cattle", calf.SpeciesCode);
            Assert.Equal("Brahman-Angus-Cross", calf.BreedId);
            Assert.Equal(dam.Id, calf.DamId.Value);
            Assert.Equal(sire.Id, calf.SireId.Value);
            Assert.Equal(AnimalSex.Female, calf.Sex);
            Assert.Equal(calf.Id, birth.OffspringGenotypes[0].AnimalId);
            Assert.Equal("cattle", birth.OffspringGenotypes[0].SpeciesCode);
            Assert.Equal(ReproductiveCycleStatus.Completed, cycle.Status);
        }

        [Fact]
        public void RejectsLitterOutsideSpeciesConfiguredRangeWithoutCompletingCycle()
        {
            var dam = new AnimalIdentity(AnimalId.NewId(), "pig", "Landrace", "farm-1",
                AnimalSex.Female, default);
            var sire = new AnimalIdentity(AnimalId.NewId(), "pig", "Duroc", "farm-1",
                AnimalSex.Male, default);
            var cycle = new ReproductiveCycle(Guid.NewGuid(), dam.Id, "pig",
                ReproductiveCycleType.Gestation, default, 114L * 24, 6, 14, sire.Id);

            Assert.Throws<ArgumentOutOfRangeException>(() => new MammalianBirthService().Deliver(
                cycle, dam, Genotype(dam), sire, Genotype(sire), "Cross",
                new[] { AnimalSex.Female, AnimalSex.Male },
                new SimulationTime(114L * 24), new SeededAlleleRandomSource(7)));
            Assert.Equal(ReproductiveCycleStatus.InProgress, cycle.Status);
        }

        [Fact]
        public void RejectsAvianSpeciesAndParentMismatch()
        {
            var dam = new AnimalIdentity(AnimalId.NewId(), "chicken", "Layer", "farm-1",
                AnimalSex.Female, default);
            var sire = new AnimalIdentity(AnimalId.NewId(), "chicken", "Layer", "farm-1",
                AnimalSex.Male, default);
            var cycle = new ReproductiveCycle(Guid.NewGuid(), dam.Id, "chicken",
                ReproductiveCycleType.Gestation, default, 24, 1, 1, sire.Id);

            Assert.Throws<InvalidOperationException>(() => new MammalianBirthService().Deliver(
                cycle, dam, Genotype(dam), sire, Genotype(sire), "Layer",
                new[] { AnimalSex.Unknown }, new SimulationTime(24), new SeededAlleleRandomSource(1)));
        }
    }
}