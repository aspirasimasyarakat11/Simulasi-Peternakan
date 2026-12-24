using System;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SourcedGrowthReferenceCatalogTests
    {
        [Fact]
        public void StarterCatalogIndexesOnlyExistingSourcedReferences()
        {
            var catalog = SourcedGrowthReferenceCatalog.CreateSourcedStarterCatalog();

            Assert.Equal(9, catalog.AgeBandReferences.Count);
            Assert.Equal(3, catalog.BaliCattleReferences.Count);
            Assert.Equal(1, catalog.GompertzReferences.Count);
            Assert.Equal("local-white-muscovy", catalog.FindGompertzReference("duck", "local-white-muscovy").BreedId);
            Assert.Equal(2, catalog.FindAgeBandReferences("GOAT", "KACANG").Count);
            Assert.Equal(1, catalog.FindAgeBandReferences("sheep", "garut").Count);
            Assert.Equal(1, catalog.FindAgeBandReferences("pig", "north-insana-local").Count);
            Assert.Equal(2, catalog.FindAgeBandReferences("chicken", "kub").Count);
            Assert.Equal(0, catalog.FindAgeBandReferences("pig", "commercial-swine").Count);
            Assert.Equal("ntt", catalog.FindBaliCattleReference("NTT").RegionCode);
        }

        [Fact]
        public void RejectsDuplicateSpeciesBreedSexScope()
        {
            var catalog = new SourcedGrowthReferenceCatalog();
            var reference = KacangGoatGrowthReferenceFactory.Create(LivestockDynasty.Core.AnimalSex.Male);
            catalog.Add(reference);

            Assert.Throws<InvalidOperationException>(() => catalog.Add(
                KacangGoatGrowthReferenceFactory.Create(LivestockDynasty.Core.AnimalSex.Male)));
        }

        [Fact]
        public void RejectsDuplicateBaliCattleRegion()
        {
            var catalog = new SourcedGrowthReferenceCatalog();
            catalog.Add(BaliCattleGrowthProfileFactory.CreateRegionalReference("Bali"));

            Assert.Throws<InvalidOperationException>(() =>
                catalog.Add(BaliCattleGrowthProfileFactory.CreateRegionalReference("BALI")));
        }

        [Fact]
        public void MissingRegionReturnsNullRatherThanInventingAReference()
        {
            var catalog = SourcedGrowthReferenceCatalog.CreateSourcedStarterCatalog();

            Assert.Null(catalog.FindBaliCattleReference("Papua"));
        }
    }
}
