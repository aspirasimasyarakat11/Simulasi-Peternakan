using System;
using LivestockDynasty.Persistence;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class FarmReportingPeriodTests
    {
        [Theory]
        [InlineData(0, 0, 0, 23)]
        [InlineData(23, 0, 0, 23)]
        [InlineData(24, 1, 24, 47)]
        [InlineData(47, 1, 24, 47)]
        [InlineData(48, 2, 48, 71)]
        public void DailyPeriodsHaveAdjacentNonOverlappingHourRanges(
            long hour, long index, long start, long end)
        {
            var period = FarmReportingPeriod.ForDay(hour);
            Assert.Equal(index, period.PeriodIndex);
            Assert.Equal(start, period.StartHour);
            Assert.Equal(end, period.EndHour);
            Assert.InRange(hour, period.StartHour, period.EndHour);
        }

        [Theory]
        [InlineData(0, 0, 0, 167)]
        [InlineData(167, 0, 0, 167)]
        [InlineData(168, 1, 168, 335)]
        [InlineData(335, 1, 168, 335)]
        [InlineData(336, 2, 336, 503)]
        public void WeeklyPeriodsAreAnchoredToSimulationHourZero(
            long hour, long index, long start, long end)
        {
            var period = FarmReportingPeriod.ForWeek(hour);
            Assert.Equal(index, period.PeriodIndex);
            Assert.Equal(start, period.StartHour);
            Assert.Equal(end, period.EndHour);
            Assert.InRange(hour, period.StartHour, period.EndHour);
        }

        [Fact]
        public void RejectsNegativeHourAndDetectsEndBoundaryOverflow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FarmReportingPeriod.ForDay(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => FarmReportingPeriod.ForWeek(-1));
            Assert.Throws<OverflowException>(() => FarmReportingPeriod.ForDay(long.MaxValue));
            Assert.Throws<OverflowException>(() => FarmReportingPeriod.ForWeek(long.MaxValue));
        }
    }
}