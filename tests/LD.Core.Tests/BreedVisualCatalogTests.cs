using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class BreedVisualCatalogTests
    {
        [Fact]
        public void VisualCatalogContainsOnlySourceBackedBreedDescriptors()
        {
            var catalog = DefaultBreedVisualCatalog.Create();
            Assert.Equal(18, catalog.Count);

            Assert.True(catalog.TryGet("cattle", "bali", out var bali));
            Assert.Contains("reddish-brown", bali.PatternDescription);
            Assert.False(string.IsNullOrWhiteSpace(bali.SourceUri));

            Assert.True(catalog.TryGet("goat", "peranakan-etawah", out var pe));
            Assert.Contains("pendulous ears", pe.DistinctiveFeatures);

            Assert.True(catalog.TryGet("duck", "magelang", out var magelang));
            Assert.Contains("neck-ring", magelang.PatternDescription);

            Assert.True(catalog.TryGet("horse", "thoroughbred", out var thoroughbred));
            Assert.Contains("65 in", thoroughbred.BodyTypeDescription);
            Assert.True(catalog.TryGet("horse", "sumbawa", out var sumbawa));
            Assert.Contains("Compact", sumbawa.BodyTypeDescription);

            Assert.True(catalog.TryGet("pig", "bali-local", out var baliPig));
            Assert.Contains("coarse hair", baliPig.CoatDescription);
            Assert.True(catalog.TryGet("pig", "toraja-local", out var torajaPig));
            Assert.Contains("pointed ears", torajaPig.DistinctiveFeatures);

            Assert.True(catalog.TryGet("pig", "timor-local", out var timor));
            Assert.Contains("black", timor.PatternDescription);
        }

        [Fact]
        public void DoesNotInventVisualProfileWhenBreedEvidenceIsMissing()
        {
            var catalog = DefaultBreedVisualCatalog.Create();
            Assert.False(catalog.TryGet("horse", "quarter-horse", out _));
        }
    }
}