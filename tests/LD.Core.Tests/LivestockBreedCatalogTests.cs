using System;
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

            Assert.Equal(29, catalog.Count);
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
                    Assert.Equal(BiologicalEvidenceGrade.GovernmentOrUniversity, breed.EvidenceGrade);
                }
            }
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