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
            var parameter = new SpeciesBiologyParameter("gestation_days", 283, "day",
                "Example cattle reproduction study", "https://example.org/cattle-study",
                "Example University", BiologicalEvidenceGrade.PeerReviewed, "Holstein dairy cattle");

            Assert.Equal("gestation_days", parameter.ParameterCode);
            Assert.Equal("Holstein dairy cattle", parameter.PopulationOrBreedScope);
            Assert.Equal(BiologicalEvidenceGrade.PeerReviewed, parameter.EvidenceGrade);
        }

        [Fact]
        public void RejectsUnsourcedParameter()
        {
            Assert.Throws<ArgumentException>(() => new SpeciesBiologyParameter(
                "maturity_age", 12, "month", " ", "https://example.org/source",
                "Publisher", BiologicalEvidenceGrade.Preliminary));
        }

        [Fact]
        public void ProfilesAreSpeciesSpecificAndVersioned()
        {
            var registry = new SpeciesBiologyProfileRegistry();
            var cattle = new SpeciesBiologyProfile("cattle", 1, "research");
            var horse = new SpeciesBiologyProfile("horse", 1, "research");
            registry.Register(cattle);
            registry.Register(horse);

            Assert.True(registry.TryGet("CATTLE", out var found));
            Assert.Same(cattle, found);
            Assert.Equal(2, registry.RegisteredSpeciesCodes.Count);
            Assert.Throws<ArgumentException>(() => new SpeciesBiologyProfile("bee", 1, "research"));
        }

        [Fact]
        public void RejectsDuplicateParameterWithinProfile()
        {
            var profile = new SpeciesBiologyProfile("duck", 1, "research");
            var parameter = new SpeciesBiologyParameter("incubation_days", 28, "day",
                "Duck incubation reference", "https://example.org/duck", "University",
                BiologicalEvidenceGrade.GovernmentOrUniversity);
            profile.AddParameter(parameter);
            Assert.Throws<InvalidOperationException>(() => profile.AddParameter(parameter));
        }
    }
}