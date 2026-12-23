using System;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class CattleHeiferBreedingReadinessEngineTests
    {
        [Theory]
        [InlineData(55, CattleHeiferWeightReadiness.BelowTarget)]
        [InlineData(60, CattleHeiferWeightReadiness.WithinTarget)]
        [InlineData(62.5, CattleHeiferWeightReadiness.WithinTarget)]
        [InlineData(65, CattleHeiferWeightReadiness.WithinTarget)]
        [InlineData(70, CattleHeiferWeightReadiness.AboveTarget)]
        public void AssessesSourcedMatureWeightPercentageTarget(double currentWeightPercent,
            CattleHeiferWeightReadiness expected)
        {
            var engine = new CattleHeiferBreedingReadinessEngine();
            var result = engine.Assess(currentWeightPercent, 100,
                CattleBeefBiologyProfileFactory.Create());

            Assert.Equal(expected, result.WeightReadiness);
            Assert.Equal(currentWeightPercent, result.MatureWeightPercentage, 10);
            Assert.Equal(60, result.TargetMinimumPercentage);
            Assert.Equal(65, result.TargetMaximumPercentage);
        }

        [Fact]
        public void RejectsInvalidWeightsAndNonBeefProfile()
        {
            var engine = new CattleHeiferBreedingReadinessEngine();
            var profile = CattleBeefBiologyProfileFactory.Create();

            Assert.Throws<ArgumentOutOfRangeException>(() => engine.Assess(0, 500, profile));
            Assert.Throws<ArgumentOutOfRangeException>(() => engine.Assess(250, double.NaN, profile));
            Assert.Throws<InvalidOperationException>(() => engine.Assess(250, 500,
                ChickenBiologyProfileFactory.Create()));
        }

        [Fact]
        public void UsesTheSuppliedMatureWeightEstimateRatherThanAnAgeOnlyRule()
        {
            var engine = new CattleHeiferBreedingReadinessEngine();
            var profile = CattleBeefBiologyProfileFactory.Create();

            var smallerFrame = engine.Assess(300, 500, profile);
            var largerFrame = engine.Assess(300, 600, profile);

            Assert.Equal(CattleHeiferWeightReadiness.WithinTarget, smallerFrame.WeightReadiness);
            Assert.Equal(CattleHeiferWeightReadiness.BelowTarget, largerFrame.WeightReadiness);
        }
    }
}