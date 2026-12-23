using System;
using System.Linq;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SpeciesNutritionEvidenceCatalogTests
    {
        [Fact]
        public void ResearchMapCoversAllSevenPlayableSpeciesWithoutApprovingGameplayTargets()
        {
            var catalog = SpeciesNutritionEvidenceCatalog.CreateResearchMap();
            Assert.Equal(7, catalog.Records.Count);
            Assert.Empty(catalog.GetSpeciesWithoutEvidence());
            Assert.Equal(7, catalog.Records.Select(x => x.SpeciesCode).Distinct().Count());
            Assert.All(catalog.Records, record =>
            {
                Assert.Equal("research", record.ReviewStatus);
                Assert.False(record.IsApprovedForGameplay);
                Assert.NotEmpty(record.AvailableMetrics);
                Assert.NotEmpty(record.Limitations);
                Assert.StartsWith("https://", record.SourceUri);
                Assert.Equal(BiologicalEvidenceGrade.GovernmentOrUniversity, record.EvidenceGrade);
            });
        }

        [Fact]
        public void KeepsEnergyAndProteinBasesExplicitForPigAndHorse()
        {
            var catalog = SpeciesNutritionEvidenceCatalog.CreateResearchMap();
            var pig = Assert.Single(catalog.FindBySpecies("pig"));
            var horse = Assert.Single(catalog.FindBySpecies("horse"));

            Assert.Contains("Net energy", pig.NutrientBasis);
            Assert.Contains(pig.Limitations, x => x.Contains("ME", StringComparison.Ordinal));
            Assert.Contains("digestible energy", horse.NutrientBasis, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(horse.Limitations, x => x.Contains("metabolizable energy", StringComparison.Ordinal));
        }

        [Fact]
        public void RejectsMissingSourceOrEvidenceLimitations()
        {
            Assert.Throws<ArgumentException>(() => new SpeciesNutritionEvidenceRecord(
                "cattle", "beef", "growth", "population", "basis",
                new[] { "crude protein" }, Array.Empty<string>(), "Source",
                "https://example.org", "Publisher",
                BiologicalEvidenceGrade.GovernmentOrUniversity, "research"));
        }
    }
}