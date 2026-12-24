using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SourcedGompertzGrowthReferenceTests
    {
        [Fact]
        public void LocalWhiteMuscovyReferenceReproducesPublishedInflectionAndObservedWindow()
        {
            var reference = LocalWhiteMuscovyGrowthReferenceFactory.Create();

            Assert.Equal("duck", reference.SpeciesCode);
            Assert.Equal("local-white-muscovy", reference.BreedId);
            Assert.Equal("Unsexed population", reference.SexScope);
            Assert.Equal(50, reference.InflectionAgeDays, 0);
            Assert.Equal(0.95329, reference.InflectionWeightKg, 5);
            Assert.Equal(0.0603, reference.GetExpectedWeightKg(1), 3);
            Assert.Equal(2.156, reference.GetExpectedWeightKg(112), 3);
            Assert.Equal(BiologicalEvidenceGrade.PeerReviewed, reference.EvidenceGrade);
            Assert.Contains("168 unsexed", reference.PopulationScope);
            Assert.Contains("not a common-duck", reference.PopulationScope);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(113)]
        public void DoesNotExtrapolateBeyondStudyObservationWindow(long ageDays)
        {
            var reference = LocalWhiteMuscovyGrowthReferenceFactory.Create();

            Assert.Throws<ArgumentOutOfRangeException>(() => reference.GetExpectedWeightKg(ageDays));
        }

        [Fact]
        public void StarterCatalogIndexesMuscovySeparatelyFromCommonDuckReferences()
        {
            var catalog = SourcedGrowthReferenceCatalog.CreateSourcedStarterCatalog();

            var reference = catalog.FindGompertzReference("DUCK", "LOCAL-WHITE-MUSCOVY");

            Assert.NotNull(reference);
            Assert.Equal(1, catalog.GompertzReferences.Count);
            Assert.Null(catalog.FindGompertzReference("duck", "common-domestic-duck"));
        }

        [Fact]
        public void RejectsDuplicateGompertzReferenceScope()
        {
            var catalog = new SourcedGrowthReferenceCatalog();
            catalog.Add(LocalWhiteMuscovyGrowthReferenceFactory.Create());

            Assert.Throws<InvalidOperationException>(() =>
                catalog.Add(LocalWhiteMuscovyGrowthReferenceFactory.Create()));
        }
    }
}
