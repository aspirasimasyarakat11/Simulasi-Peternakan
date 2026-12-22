using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class GenotypeInheritanceTests
    {
        private sealed class FixedAlleleRandom : IAlleleRandomSource
        {
            private readonly int[] _values;
            private int _index;
            public FixedAlleleRandom(params int[] values) { _values = values; }
            public int NextAlleleIndex() => _values[_index++];
        }

        private static AnimalIdentity Parent(AnimalSex sex)
        {
            return new AnimalIdentity(AnimalId.NewId(), "cattle", "breed-a", "farm-a", sex, new SimulationTime(0));
        }

        [Fact]
        public void OffspringReceivesOneAlleleFromEachParent()
        {
            var dam = Parent(AnimalSex.Female);
            var sire = Parent(AnimalSex.Male);
            var damGenes = new GenotypeProfile(dam.Id, "cattle", new[] {
                new LocusGenotype("coat", "black", "red"),
                new LocusGenotype("horn", "polled", "horned")
            });
            var sireGenes = new GenotypeProfile(sire.Id, "cattle", new[] {
                new LocusGenotype("coat", "red", "white"),
                new LocusGenotype("horn", "horned", "polled")
            });

            var child = new GenotypeInheritanceEngine().CreateOffspring(dam, damGenes, sire, sireGenes,
                AnimalId.NewId(), new FixedAlleleRandom(0, 1, 1, 0));

            Assert.Equal("black", child.GetLocus("coat").MaternalAllele);
            Assert.Equal("white", child.GetLocus("coat").PaternalAllele);
            Assert.Equal("polled", child.GetLocus("horn").MaternalAllele);
            Assert.Equal("horned", child.GetLocus("horn").PaternalAllele);
        }

        [Fact]
        public void RejectsCrossSpeciesMating()
        {
            var dam = Parent(AnimalSex.Female);
            var sire = new AnimalIdentity(AnimalId.NewId(), "goat", "breed-b", "farm-a",
                AnimalSex.Male, new SimulationTime(0));
            var damGenes = new GenotypeProfile(dam.Id, "cattle", new[] { new LocusGenotype("x", "A", "a") });
            var sireGenes = new GenotypeProfile(sire.Id, "goat", new[] { new LocusGenotype("x", "B", "b") });

            Assert.Throws<InvalidOperationException>(() => new GenotypeInheritanceEngine().CreateOffspring(
                dam, damGenes, sire, sireGenes, AnimalId.NewId(), new FixedAlleleRandom(0, 0)));
        }

        [Fact]
        public void RejectsMismatchedLocusSchemas()
        {
            var dam = Parent(AnimalSex.Female);
            var sire = Parent(AnimalSex.Male);
            var damGenes = new GenotypeProfile(dam.Id, "cattle", new[] { new LocusGenotype("coat", "A", "a") });
            var sireGenes = new GenotypeProfile(sire.Id, "cattle", new[] { new LocusGenotype("horn", "B", "b") });

            Assert.Throws<InvalidOperationException>(() => new GenotypeInheritanceEngine().CreateOffspring(
                dam, damGenes, sire, sireGenes, AnimalId.NewId(), new FixedAlleleRandom(0, 0)));
        }
    }
}
