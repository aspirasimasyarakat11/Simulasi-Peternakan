using System;
using System.Linq;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class LivestockBreedCatalogTests
    {
        [Fact]
        public void StarterCatalogCoversAllSevenSpeciesWithSourcedProductionPurposes()
        {
            var catalog = DefaultLivestockBreedCatalog.Create();
            string[] species = { "cattle", "chicken", "goat", "sheep", "pig", "duck", "horse" };

            Assert.Equal(52, catalog.Count);
            foreach (var speciesCode in species)
            {
                var breeds = catalog.GetBySpecies(speciesCode);
                Assert.NotEmpty(breeds);
                foreach (var breed in breeds)
                {
                    Assert.Equal(speciesCode, breed.SpeciesCode);
                    Assert.NotEmpty(breed.ProductionPurposes);
                    Assert.False(string.IsNullOrWhiteSpace(breed.SourceTitle));
                    Assert.StartsWith("https://", breed.SourceUri);
                    Assert.True(breed.EvidenceGrade == BiologicalEvidenceGrade.GovernmentOrUniversity ||
                        breed.EvidenceGrade == BiologicalEvidenceGrade.PeerReviewed ||
                        breed.EvidenceGrade == BiologicalEvidenceGrade.IndustryReference);
                }
            }
        }

        [Fact]
        public void BreedIdsAreGloballyUniqueForThePersistentSqliteBreedKey()
        {
            var catalog = DefaultLivestockBreedCatalog.Create();
            var ids = catalog.All.Select(x => x.BreedId).ToArray();

            Assert.Equal(ids.Length, ids.Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.True(catalog.TryGet("duck", "bali-local-duck", out _));
        }

        [Fact]
        public void BreedLookupsAreSpeciesScopedAndPreserveUnverifiedOriginAsUnknown()
        {
            var catalog = DefaultLivestockBreedCatalog.Create();
            Assert.True(catalog.TryGet("horse", "thoroughbred", out var horse));
            Assert.Equal("Thoroughbred", horse.DisplayName);
            Assert.Contains("racing", horse.ProductionPurposes);
            Assert.Null(horse.OriginRegion);

            Assert.False(catalog.TryGet("cattle", "thoroughbred", out _));
            Assert.True(catalog.TryGet("duck", "alabio", out var alabio));
            Assert.Equal("Indonesia", alabio.OriginRegion);
        }


        [Fact]
        public void IndonesianLocalBreedsAreIncludedAsDistinctCatalogueEntries()
        {
            var catalog = DefaultLivestockBreedCatalog.Create();
            Assert.True(catalog.TryGet("cattle", "bali", out var bali));
            Assert.Contains("native-genetic-resource", bali.ProductionPurposes);
            Assert.True(catalog.TryGet("chicken", "kub-1", out var kub));
            Assert.Contains("dual-purpose", kub.ProductionPurposes);
            Assert.True(catalog.TryGet("chicken", "ross-308", out var ross));
            Assert.Contains("commercial-broiler-line", ross.ProductionPurposes);
            Assert.Equal(BiologicalEvidenceGrade.IndustryReference, ross.EvidenceGrade);
            Assert.True(catalog.TryGet("goat", "peranakan-etawah", out var pe));
            Assert.Contains("dairy", pe.ProductionPurposes);
            Assert.True(catalog.TryGet("sheep", "garut", out var garut));
            Assert.Equal("Indonesia (West Java)", garut.OriginRegion);
            Assert.True(catalog.TryGet("duck", "mojosari", out var mojosari));
            Assert.Contains("egg", mojosari.ProductionPurposes);
        }


        [Fact]
        public void IndonesianLocalPigAndHorseLinesAreAvailable()
        {
            var catalog = DefaultLivestockBreedCatalog.Create();
            Assert.True(catalog.TryGet("pig", "bali-local", out var baliPig));
            Assert.Contains("local-genetic-resource", baliPig.ProductionPurposes);
            Assert.True(catalog.TryGet("pig", "nias-local", out var niasPig));
            Assert.Equal("Babi Nias", niasPig.DisplayName);
            Assert.True(catalog.TryGet("horse", "sumbawa", out var sumbawaHorse));
            Assert.Equal("Kuda Sumbawa", sumbawaHorse.DisplayName);
        }


        [Fact]
        public void IndonesianDuckReciprocalCrossesAreDistinctDirectionalLines()
        {
            var catalog = DefaultLivestockBreedCatalog.Create();
            Assert.True(catalog.TryGet("duck", "alabio-mojosari-am", out var am));
            Assert.True(catalog.TryGet("duck", "mojosari-alabio-ma", out var ma));
            Assert.Contains("crossbred-line", am.ProductionPurposes);
            Assert.Contains("crossbred-line", ma.ProductionPurposes);
            Assert.Equal(BiologicalEvidenceGrade.PeerReviewed, am.EvidenceGrade);
            Assert.Equal(BiologicalEvidenceGrade.PeerReviewed, ma.EvidenceGrade);
            Assert.Contains("Alabio sire", am.Notes);
            Assert.Contains("Mojosari sire", ma.Notes);
        }


        [Fact]
        public void SaperaIsRegisteredAsDirectionSpecificDairyCrossbredLine()
        {
            var catalog = DefaultLivestockBreedCatalog.Create();
            Assert.True(catalog.TryGet("goat", "sapera", out var sapera));
            Assert.Contains("dairy", sapera.ProductionPurposes);
            Assert.Contains("crossbred-line", sapera.ProductionPurposes);
            Assert.Equal(BiologicalEvidenceGrade.PeerReviewed, sapera.EvidenceGrade);
            Assert.Contains("Saanen sire", sapera.DisplayName);
            Assert.Contains("PE dam", sapera.DisplayName);
        }

        [Fact]
        public void RejectsDuplicateBreedIdWithinSpecies()
        {
            var catalog = new LivestockBreedCatalog();
            var breed = new LivestockBreedDefinition("test", "goat", "Test Goat", null,
                new[] { "meat" }, "Test source", "https://example.org/test",
                "Test publisher", BiologicalEvidenceGrade.Preliminary);
            catalog.Register(breed);
            Assert.Throws<InvalidOperationException>(() => catalog.Register(breed));
        }
    }
}