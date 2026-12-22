using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class WorldClockSnapshotTests
    {
        [Fact]
        public void SnapshotRestoresClockWithoutLosingAccumulatorOrSpeed()
        {
            var clock = new WorldClock(new SimulationTime(12), 60, 2, 17.5);
            var snapshot = WorldClockSnapshot.Capture(clock, DateTimeOffset.Parse("2026-12-22T12:00:00+07:00"));
            var restored = snapshot.Restore(60);

            Assert.Equal(12L, restored.CurrentTime.TotalHours);
            Assert.Equal(17.5, restored.AccumulatorSeconds);
            Assert.Equal(2.0, restored.SpeedMultiplier);
        }

        [Fact]
        public void SnapshotRejectsInvalidAccumulator()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new WorldClockSnapshot(new SimulationTime(0), -1, 1, DateTimeOffset.UtcNow));
        }
    }
}
