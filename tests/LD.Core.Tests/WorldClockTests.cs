using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class WorldClockTests
    {
        [Fact]
        public void AdvancesOnlyWhenOneHourHasAccumulated()
        {
            var clock = new WorldClock(new SimulationTime(0), secondsPerSimulationHour: 60);
            Assert.Equal(0, clock.AdvanceRealSeconds(59));
            Assert.Equal(0L, clock.CurrentTime.TotalHours);
            Assert.Equal(1, clock.AdvanceRealSeconds(1));
            Assert.Equal(1L, clock.CurrentTime.TotalHours);
        }

        [Fact]
        public void CatchUpLimitPreservesBacklog()
        {
            var clock = new WorldClock(new SimulationTime(0), secondsPerSimulationHour: 60);
            Assert.Equal(2, clock.AdvanceRealSeconds(300, maxCatchUpHours: 2));
            Assert.Equal(2L, clock.CurrentTime.TotalHours);
            Assert.Equal(180.0, clock.AccumulatorSeconds);
            Assert.Equal(3, clock.AdvanceRealSeconds(0, maxCatchUpHours: 3));
            Assert.Equal(5L, clock.CurrentTime.TotalHours);
        }

        [Fact]
        public void SpeedMultiplierChangesSimulationRate()
        {
            var clock = new WorldClock(new SimulationTime(0), secondsPerSimulationHour: 60, speedMultiplier: 2);
            Assert.Equal(2, clock.AdvanceRealSeconds(60));
        }

        [Fact]
        public void EmitsEveryAdvancedHour()
        {
            var clock = new WorldClock(new SimulationTime(0));
            int events = 0;
            clock.HourAdvanced += _ => events++;
            clock.AdvanceHours(7);
            Assert.Equal(7, events);
        }
    }
}
