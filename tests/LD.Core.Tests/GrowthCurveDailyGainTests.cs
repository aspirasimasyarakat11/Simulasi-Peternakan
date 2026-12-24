using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class GrowthCurveDailyGainTests
    {
        [Fact]
        public void CalculatesAverageDailyGainAcrossInterpolatedReferenceInterval()
        {
            var curve = new GrowthCurve("test", new[]
            {
                new GrowthCurvePoint(0, 40),
                new GrowthCurvePoint(48, 52),
                new GrowthCurvePoint(96, 76)
            });

            Assert.Equal(9, curve.GetAverageDailyGainKg(24, 72), 6);
        }

        [Fact]
        public void RejectsIntervalsOutsideEvidenceAndInvalidRanges()
        {
            var curve = new GrowthCurve("test", new[]
            {
                new GrowthCurvePoint(24, 40),
                new GrowthCurvePoint(96, 76)
            });

            Assert.Throws<ArgumentOutOfRangeException>(() => curve.GetAverageDailyGainKg(0, 48));
            Assert.Throws<ArgumentOutOfRangeException>(() => curve.GetAverageDailyGainKg(48, 120));
            Assert.Throws<ArgumentOutOfRangeException>(() => curve.GetAverageDailyGainKg(48, 48));
            Assert.Throws<ArgumentOutOfRangeException>(() => curve.GetAverageDailyGainKg(-1, 48));
        }
    }
}