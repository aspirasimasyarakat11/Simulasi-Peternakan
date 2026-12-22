using System;
using System.Collections.Generic;
using Xunit;

namespace LivestockDynasty.Core.Tests
{
    public sealed class AvianHatchlingCreationTests
    {
        private sealed class SequenceRandom : IAlleleRandomSource
        {
            private readonly Queue<int> _values;
            public SequenceRandom(params int[] values) { _values = new Queue<int>(values); }
            public int NextAlleleIndex() => _values.Dequeue();
        }

        [Fact]
        public void HatchingCreatesIndividualWithParentageAndInheritedGenotype()
        {
            var damId = AnimalId.NewId();
            var sireId = AnimalId.NewId();
            var dam = new AnimalIdentity(damId, "chicken", "line-a", "farm-1", AnimalSex.Female, new SimulationTime(0));
            var sire = new AnimalIdentity(sireId, "chicken", "line-a", "farm-1", AnimalSex.Male, new SimulationTime(0));
            var damGenotype = new GenotypeProfile(damId, "chicken", new[] { new LocusGenotype("comb", "R", "r") });
            var sireGenotype = new GenotypeProfile(sireId, "chicken", new[] { new LocusGenotype("comb", "r", "r") });
            var egg = new AvianEgg(Guid.NewGuid(), damId, "chicken", new SimulationTime(10));
            egg.MarkFertilized(sireId);
            egg.BeginIncubation(new SimulationTime(10), 21 * 24);

            var result = new AvianHatchlingCreationService().Hatch(egg, dam, damGenotype, sire, sireGenotype,
                "farm-1", "line-a", new SimulationTime(10 + 21 * 24), new SequenceRandom(0, 1));

            Assert.Equal(AvianEggStatus.Hatched, egg.Status);
            Assert.Equal(result.Identity.Id, egg.HatchlingId.Value);
            Assert.Equal(damId, result.Identity.DamId.Value);
            Assert.Equal(sireId, result.Identity.SireId.Value);
            Assert.Equal(AnimalSex.Unknown, result.Identity.Sex);
            Assert.Equal("R", result.Genotype.GetLocus("comb").MaternalAllele);
            Assert.Equal("r", result.Genotype.GetLocus("comb").PaternalAllele);
            Assert.Equal(result.Identity.Id, result.Genotype.AnimalId);
            Assert.Equal(egg.EggId, result.EggId);
        }

        [Fact]
        public void HatchingRejectsWrongParentsWithoutMutatingEgg()
        {
            var damId = AnimalId.NewId();
            var sireId = AnimalId.NewId();
            var wrongDamId = AnimalId.NewId();
            var dam = new AnimalIdentity(damId, "duck", "line-a", "farm-1", AnimalSex.Female, new SimulationTime(0));
            var sire = new AnimalIdentity(sireId, "duck", "line-a", "farm-1", AnimalSex.Male, new SimulationTime(0));
            var wrongDam = new AnimalIdentity(wrongDamId, "duck", "line-a", "farm-1", AnimalSex.Female, new SimulationTime(0));
            var damGenotype = new GenotypeProfile(damId, "duck", new[] { new LocusGenotype("bill", "A", "a") });
            var sireGenotype = new GenotypeProfile(sireId, "duck", new[] { new LocusGenotype("bill", "a", "a") });
            var wrongGenotype = new GenotypeProfile(wrongDamId, "duck", new[] { new LocusGenotype("bill", "A", "a") });
            var egg = new AvianEgg(Guid.NewGuid(), damId, "duck", new SimulationTime(0));
            egg.MarkFertilized(sireId);
            egg.BeginIncubation(new SimulationTime(0), 28 * 24);

            Assert.Throws<InvalidOperationException>(() => new AvianHatchlingCreationService().Hatch(egg, wrongDam,
                wrongGenotype, sire, sireGenotype, "farm-1", "line-a", new SimulationTime(28 * 24),
                new SequenceRandom(0, 0)));
            Assert.Equal(AvianEggStatus.Incubating, egg.Status);
        }

        [Fact]
        public void HatchingCannotOccurBeforeDueTime()
        {
            var damId = AnimalId.NewId();
            var sireId = AnimalId.NewId();
            var dam = new AnimalIdentity(damId, "chicken", "line-a", "farm-1", AnimalSex.Female, new SimulationTime(0));
            var sire = new AnimalIdentity(sireId, "chicken", "line-a", "farm-1", AnimalSex.Male, new SimulationTime(0));
            var damGenotype = new GenotypeProfile(damId, "chicken", new[] { new LocusGenotype("l", "A", "a") });
            var sireGenotype = new GenotypeProfile(sireId, "chicken", new[] { new LocusGenotype("l", "a", "a") });
            var egg = new AvianEgg(Guid.NewGuid(), damId, "chicken", new SimulationTime(0));
            egg.MarkFertilized(sireId);
            egg.BeginIncubation(new SimulationTime(0), 21 * 24);

            Assert.Throws<InvalidOperationException>(() => new AvianHatchlingCreationService().Hatch(egg, dam,
                damGenotype, sire, sireGenotype, "farm-1", "line-a", new SimulationTime(21 * 24 - 1),
                new SequenceRandom(0, 0)));
            Assert.Equal(AvianEggStatus.Incubating, egg.Status);
        }
    }
}