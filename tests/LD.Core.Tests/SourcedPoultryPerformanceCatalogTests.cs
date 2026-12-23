using System;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SourcedPoultryPerformanceCatalogTests
    {
        [Fact]
        public void StarterCatalogIndexesRossBroilerAndPekinDuckPerformanceReferences()
        {
            var catalog = SourcedPoultryPerformanceCatalog.CreateSourcedStarterCatalog();

            Assert.Equal(2, catalog.References.Count);
            var ross = catalog.Find("CHICKEN", "ROSS-308");
            Assert.NotNull(ross);
            Assert.Equal(57, ross.Points.Count);
            Assert.Equal(0.213, ross.FindPoint(7).BodyWeightKg, 6);
            Assert.Equal(0.035, ross.FindPoint(7).DailyFeedIntakeKg.Value, 6);
            Assert.Equal(0.166, ross.FindPoint(7).CumulativeFeedIntakeKg.Value, 6);
            Assert.Equal(0.780, ross.FindPoint(7).FeedConversionRatio.Value, 6);

            var pekin = catalog.Find("duck", "pekin");
            Assert.NotNull(pekin);
            Assert.Equal(8, pekin.Points.Count);
            Assert.Equal(0.24825, pekin.FindPoint(7).BodyWeightKg, 6);
            Assert.Equal(0.238, pekin.FindPoint(7).MinimumWeightKg, 6);
            Assert.Equal(0.264, pekin.FindPoint(7).MaximumWeightKg, 6);
            Assert.Null(pekin.FindPoint(33));
        }

        [Fact]
        public void CatalogRejectsDuplicateSpeciesLineAndScope()
        {
            var catalog = new SourcedPoultryPerformanceCatalog();
            catalog.Add(Ross308BroilerPerformanceFactory.CreateAsHatched());

            Assert.Throws<InvalidOperationException>(() =>
                catalog.Add(Ross308BroilerPerformanceFactory.CreateAsHatched()));
        }

        [Fact]
        public void FindRequiresSpeciesAndBreedAndReturnsNullForUnsupportedLine()
        {
            var catalog = SourcedPoultryPerformanceCatalog.CreateSourcedStarterCatalog();

            Assert.Throws<ArgumentException>(() => catalog.Find("", "ross-308"));
            Assert.Throws<ArgumentException>(() => catalog.Find("chicken", ""));
            Assert.Null(catalog.Find("chicken", "kub-1"));
            Assert.Null(catalog.Find("duck", "muscovy"));
        }
    }
}
