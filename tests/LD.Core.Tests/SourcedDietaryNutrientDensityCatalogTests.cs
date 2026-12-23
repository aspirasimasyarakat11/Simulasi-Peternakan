using System;
using System.Linq;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SourcedDietaryNutrientDensityCatalogTests
    {
        [Fact]
        public void ResearchCatalogAddsScopedReferencesForChickenDuckAndPig()
        {
            var references = SourcedDietaryNutrientDensityCatalog.CreateResearchReferences();
            Assert.Equal(13, references.Count);
            Assert.Equal(2, references.Count(x => x.SpeciesCode == "chicken"));
            Assert.Equal(4, references.Count(x => x.SpeciesCode == "duck"));
            Assert.Equal(7, references.Count(x => x.SpeciesCode == "pig"));
            Assert.All(references, x =>
            {
                Assert.Equal("research", x.ReviewStatus);
                Assert.False(x.IsApprovedForGameplay);
                Assert.False(string.IsNullOrWhiteSpace(x.PopulationScope));
                Assert.False(string.IsNullOrWhiteSpace(x.SourceUri));
                Assert.Equal(BiologicalEvidenceGrade.GovernmentOrUniversity, x.EvidenceGrade);
            });
        }

        [Fact]
        public void ChickenAndDuckReferencesPreserveDietaryEnergyAndNutrientBases()
        {
            var references = SourcedDietaryNutrientDensityCatalog.CreateResearchReferences();
            var broilerStarter = references.Single(x =>
                x.SpeciesCode == "chicken" && x.ProductionStage == "starter-0-3-weeks");
            Assert.Equal("ME", broilerStarter.EnergySystem);
            Assert.Equal(2900, broilerStarter.EnergyKcalPerKg);
            Assert.Equal(23, broilerStarter.CrudeProteinPercent);
            Assert.Equal(1.20, broilerStarter.LysinePercent);
            Assert.Equal("reported-total", broilerStarter.LysineBasis);
            Assert.Equal("available", broilerStarter.PhosphorusBasis);

            var duckLayer = references.Single(x =>
                x.SpeciesCode == "duck" && x.ProductionStage == "layer");
            Assert.Equal(3.0, duckLayer.CalciumPercent);
            Assert.Equal(0.35, duckLayer.PhosphorusPercent);
            Assert.Equal("available", duckLayer.PhosphorusBasis);
        }

        [Fact]
        public void PigReferencesKeepNetEnergyAndDigestibleLysineDistinct()
        {
            var references = SourcedDietaryNutrientDensityCatalog.CreateResearchReferences();
            var pig = references.Single(x =>
                x.SpeciesCode == "pig" && x.ProductionStage == "55-110-lb");
            Assert.Equal("NE", pig.EnergySystem);
            Assert.Equal(2475, pig.EnergyKcalPerKg);
            Assert.Equal(0.98, pig.LysinePercent);
            Assert.Equal("standardized-ileal-digestible", pig.LysineBasis);
            Assert.Equal("total", pig.PhosphorusBasis);
            Assert.Null(pig.CrudeProteinPercent);
        }

        [Fact]
        public void RejectsInvalidDietDensityValuesAndMissingNutrientBasis()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DietaryNutrientDensityReference(
                "chicken", "broiler", "starter", "population", "ME", -3000, 20,
                1.0, "total", 1.0, 0.5, "available", "Source",
                "https://example.org/source", "Publisher",
                BiologicalEvidenceGrade.GovernmentOrUniversity, "research"));

            Assert.Throws<ArgumentException>(() => new DietaryNutrientDensityReference(
                "pig", "grower", "finisher", "population", "NE", 2400, null,
                0.9, null, 0.6, 0.4, "total", "Source",
                "https://example.org/source", "Publisher",
                BiologicalEvidenceGrade.GovernmentOrUniversity, "research"));
        }
    }
}
