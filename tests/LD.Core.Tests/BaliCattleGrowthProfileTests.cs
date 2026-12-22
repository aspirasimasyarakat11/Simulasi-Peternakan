using System;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class BaliCattleGrowthProfileTests
    {
        [Theory]
        [InlineData("Bali", 17, 70, 88, 137, 236, 329)]
        [InlineData("NTT", 12.75, 46, 78, 117.5, 190, 386.5)]
        [InlineData("Sulawesi Selatan", 12.5, 40, 72.5, 108.5, 180, 280)]
        public void RegionalCurvesPreserveSourcedWeightBenchmarks(
            string region, double birth, double day120, double day205,
            double day365, double firstCalving, double adult)
        {
            var reference = BaliCattleGrowthProfileFactory.CreateRegionalReference(region);
            var curve = reference.Curve;

            Assert.Equal(BiologicalEvidenceGrade.PeerReviewed, reference.EvidenceGrade);
            Assert.StartsWith("bali-cattle-", curve.CurveId);
            Assert.Equal(birth, curve.GetTargetWeightKg(0));
            Assert.Equal(day120, curve.GetTargetWeightKg(120L * 24L));
            Assert.Equal(day205, curve.GetTargetWeightKg(205L * 24L));
            Assert.Equal(day365, curve.GetTargetWeightKg(365L * 24L));
            Assert.Equal(firstCalving, curve.GetTargetWeightKg(913L * 24L));
            Assert.Equal(adult, curve.GetTargetWeightKg(1825L * 24L));
            Assert.Contains(region == "NTT" ? "Nusa Tenggara Timur" :
                region == "Bali" ? "Bali" : "South Sulawesi", reference.PopulationScope);
        }

        [Fact]
        public void RejectsUnsupportedRegionalGrowthReference()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                BaliCattleGrowthProfileFactory.CreateRegionalReference("unknown"));
        }
    }
}