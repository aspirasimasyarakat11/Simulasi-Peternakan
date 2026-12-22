using System;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SpeciesBiologyProfileTests
    {
        [Fact]
        public void ParameterRequiresSourceAndRetainsPopulationScope()
        {
            var parameter = new SpeciesBiologyParameter("test_parameter", 1, "unit",
                "Test fixture source", "https://example.org/test-fixture",
                "Test publisher", BiologicalEvidenceGrade.PeerReviewed, "Test population");

            Assert.Equal("test_parameter", parameter.ParameterCode);
            Assert.Equal("Test population", parameter.PopulationOrBreedScope);
            Assert.Equal(BiologicalEvidenceGrade.PeerReviewed, parameter.EvidenceGrade);
        }

        [Fact]
        public void RejectsUnsourcedParameter()
        {
            Assert.Throws<ArgumentException>(() => new SpeciesBiologyParameter(
                "test_parameter", 1, "unit", " ", "https://example.org/test-fixture",
                "Test publisher", BiologicalEvidenceGrade.Preliminary));
        }

        [Fact]
        public void CreatesSevenIndependentResearchProfilesWithoutInventedBiology()
        {
            var registry = DefaultSpeciesProfileCatalog.CreateResearchRegistry();
            string[] codes = { "cattle", "chicken", "goat", "sheep", "pig", "duck", "horse" };

            Assert.Equal(7, registry.RegisteredSpeciesCodes.Count);
            foreach (var code in codes)
            {
                Assert.True(registry.TryGet(code, out var profile));
                Assert.Equal(code, profile.SpeciesCode);
                Assert.Equal("research", profile.ReviewStatus);
                Assert.Empty(profile.ParameterCodes);
            }
        }

        [Fact]
        public void RejectsDuplicateParameterWithinProfile()
        {
            var profile = new SpeciesBiologyProfile("duck", 1, "research");
            var parameter = new SpeciesBiologyParameter("test_parameter", 1, "unit",
                "Test fixture source", "https://example.org/test-fixture", "Test publisher",
                BiologicalEvidenceGrade.GovernmentOrUniversity);
            profile.AddParameter(parameter);
            Assert.Throws<InvalidOperationException>(() => profile.AddParameter(parameter));
        }
    }
}