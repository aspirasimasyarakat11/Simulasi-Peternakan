using System;
using System.Collections.Generic;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AvianFertilizationServiceTests
    {
        private static AnimalId Id(int n) => new AnimalId(Guid.Parse($"00000000-0000-0000-0000-{n:000000000000}"));
        private static AnimalIdentity Bird(int id, AnimalSex sex, string species = "chicken") =>
            new AnimalIdentity(Id(id), species, "line", "farm", sex, new SimulationTime(0));

        [Fact]
        public void RecentMatingCanFertilizeEggAndRecordsSireIdentity()
        {
            var dam = Bird(1, AnimalSex.Female);
            var sire = Bird(2, AnimalSex.Male);
            var mating = new AvianMatingRecord(dam, AnimalLifecycleStatus.Alive,
                sire, AnimalLifecycleStatus.Alive, new SimulationTime(100));
            var egg = new AvianEgg(Guid.Parse("10000000-0000-0000-0000-000000000001"),
                dam.Id, "chicken", new SimulationTime(120));
            var result = new AvianFertilizationService().Assess(egg,
                new[] { mating }, new AvianFertilityProfile("chicken", 48, 1), 1234);

            Assert.True(result.Fertilized);
            Assert.Equal(sire.Id, egg.SireId.Value);
            Assert.Equal(AvianEggStatus.Fertilized, egg.Status);
        }

        [Fact]
        public void MatingRequiresVerifiedBirthTimesForBothParents()
        {
            var unknownDam = new AnimalIdentity(Id(11), "chicken", "line", "farm",
                AnimalSex.Female, new SimulationTime(0), birthTimeKnown: false);
            var knownSire = Bird(12, AnimalSex.Male);
            Assert.Throws<InvalidOperationException>(() => new AvianMatingRecord(
                unknownDam, AnimalLifecycleStatus.Alive, knownSire,
                AnimalLifecycleStatus.Alive, new SimulationTime(100)));
        }

        [Fact]
        public void EggWithoutEligibleMatingIsMarkedInfertile()
        {
            var dam = Bird(1, AnimalSex.Female);
            var sire = Bird(2, AnimalSex.Male);
            var mating = new AvianMatingRecord(dam, AnimalLifecycleStatus.Alive,
                sire, AnimalLifecycleStatus.Alive, new SimulationTime(10));
            var egg = new AvianEgg(Guid.NewGuid(), dam.Id, "chicken", new SimulationTime(100));
            var result = new AvianFertilizationService().Assess(egg,
                new[] { mating }, new AvianFertilityProfile("chicken", 48, 1), 5);

            Assert.False(result.Fertilized);
            Assert.Equal(AvianEggStatus.Infertile, egg.Status);
            Assert.Null(result.SireId);
        }

        [Fact]
        public void FertilizationRollIsDeterministicForEggAndWorldSeed()
        {
            var dam = Bird(1, AnimalSex.Female);
            var sire = Bird(2, AnimalSex.Male);
            var mating = new AvianMatingRecord(dam, AnimalLifecycleStatus.Alive,
                sire, AnimalLifecycleStatus.Alive, new SimulationTime(100));
            var eggId = Guid.Parse("20000000-0000-0000-0000-000000000002");
            var profile = new AvianFertilityProfile("chicken", 48, 0.5);
            var first = new AvianEgg(eggId, dam.Id, "chicken", new SimulationTime(120));
            var second = new AvianEgg(eggId, dam.Id, "chicken", new SimulationTime(120));

            var service = new AvianFertilizationService();
            var firstResult = service.Assess(first, new[] { mating }, profile, 99);
            var secondResult = service.Assess(second, new[] { mating }, profile, 99);

            Assert.Equal(firstResult.Fertilized, secondResult.Fertilized);
            Assert.Equal(first.Status, second.Status);
        }

        [Fact]
        public void MatingRecordRejectsInvalidPairAndDeadBirds()
        {
            var female = Bird(1, AnimalSex.Female);
            var male = Bird(2, AnimalSex.Male);
            var otherSpecies = Bird(3, AnimalSex.Male, "duck");
            Assert.Throws<InvalidOperationException>(() => new AvianMatingRecord(
                female, AnimalLifecycleStatus.Alive, otherSpecies, AnimalLifecycleStatus.Alive, new SimulationTime(10)));
            Assert.Throws<InvalidOperationException>(() => new AvianMatingRecord(
                female, AnimalLifecycleStatus.Alive, male, AnimalLifecycleStatus.Deceased, new SimulationTime(10)));
        }
    }
}
