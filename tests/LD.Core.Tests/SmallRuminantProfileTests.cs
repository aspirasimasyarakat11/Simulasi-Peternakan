using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SmallRuminantProfileTests
    {
        [Fact]
        public void GoatGestationProfileCarriesSourcedRangeAndBuildsRuntimeCycle()
        {
            var biology = GoatBiologyProfileFactory.Create();
            Assert.True(biology.TryGetParameter("gestation_min_days", out var min));
            Assert.True(biology.TryGetParameter("gestation_max_days", out var max));
            Assert.Equal(148, min.Value);
            Assert.Equal(152, max.Value);
            Assert.Equal(BiologicalEvidenceGrade.GovernmentOrUniversity, min.EvidenceGrade);

            var runtime = SmallRuminantReproductionProfileFactory.CreateGoatGestation(
                24L * 365L, 24L * 365L, 24L * 30L, 1, 3);
            Assert.Equal("goat", runtime.SpeciesCode);
            Assert.Equal(150L * 24L, runtime.DurationHours);
            Assert.Equal(1, runtime.ExpectedOffspringMinimum);
            Assert.Equal(3, runtime.ExpectedOffspringMaximum);
        }

        [Fact]
        public void SheepGestationUsesDistinctMeatAndWoolReferenceRanges()
        {
            var biology = SheepBiologyProfileFactory.Create();
            Assert.True(biology.TryGetParameter("meat_sheep_gestation_min_days", out var meatMin));
            Assert.True(biology.TryGetParameter("meat_sheep_gestation_max_days", out var meatMax));
            Assert.True(biology.TryGetParameter("wool_sheep_gestation_min_days", out var woolMin));
            Assert.True(biology.TryGetParameter("wool_sheep_gestation_max_days", out var woolMax));
            Assert.Equal(144, meatMin.Value);
            Assert.Equal(147, meatMax.Value);
            Assert.Equal(148, woolMin.Value);
            Assert.Equal(151, woolMax.Value);

            var meat = SmallRuminantReproductionProfileFactory.CreateSheepGestation(
                SheepProductionType.Meat, 24L * 365L, 24L * 365L, 24L * 30L, 1, 3);
            var wool = SmallRuminantReproductionProfileFactory.CreateSheepGestation(
                SheepProductionType.Wool, 24L * 365L, 24L * 365L, 24L * 30L, 1, 2);

            Assert.Equal(145.5d * 24d, meat.DurationHours);
            Assert.Equal(149.5d * 24d, wool.DurationHours);
        }

        [Fact]
        public void RejectsUnknownSheepProductionType()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                SmallRuminantReproductionProfileFactory.CreateSheepGestation(
                    (SheepProductionType)99, 1, 1, 1, 1, 1));
        }
    }
}