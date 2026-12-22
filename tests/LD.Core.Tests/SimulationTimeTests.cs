using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SimulationTimeTests
    {
        [Fact]
        public void ConvertsAbsoluteHoursToCalendarParts()
        {
            var time = new SimulationTime(24 * 365 + 27);
            Assert.Equal(27L, time.TotalDays);
            Assert.Equal(3, time.HourOfDay);
            Assert.Equal(28, time.DayOfYear);
            Assert.Equal(1L, time.YearIndex);
        }

        [Fact]
        public void AddHoursReturnsNewValue()
        {
            var start = new SimulationTime(10);
            Assert.Equal(15L, start.AddHours(5).TotalHours);
            Assert.Equal(10L, start.TotalHours);
        }

        [Fact]
        public void RejectsNegativeTime()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SimulationTime(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SimulationTime(0).AddHours(-1));
        }

        [Fact]
        public void DetectsOverflow()
        {
            Assert.Throws<OverflowException>(() => new SimulationTime(long.MaxValue).AddHours(1));
        }
    }
}
