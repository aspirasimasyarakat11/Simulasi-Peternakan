using System;

namespace LivestockDynasty.Core
{
    /// <summary>Serializable clock state needed to resume simulation without losing elapsed time.</summary>
    public sealed class WorldClockSnapshot
    {
        public SimulationTime CurrentTime { get; }
        public double AccumulatorSeconds { get; }
        public double SpeedMultiplier { get; }
        public DateTimeOffset SavedAtUtc { get; }

        public WorldClockSnapshot(SimulationTime currentTime, double accumulatorSeconds,
            double speedMultiplier, DateTimeOffset savedAtUtc)
        {
            if (double.IsNaN(accumulatorSeconds) || double.IsInfinity(accumulatorSeconds) || accumulatorSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(accumulatorSeconds));
            if (double.IsNaN(speedMultiplier) || double.IsInfinity(speedMultiplier) || speedMultiplier < 0)
                throw new ArgumentOutOfRangeException(nameof(speedMultiplier));
            CurrentTime = currentTime;
            AccumulatorSeconds = accumulatorSeconds;
            SpeedMultiplier = speedMultiplier;
            SavedAtUtc = savedAtUtc.ToUniversalTime();
        }

        public WorldClock Restore(double secondsPerSimulationHour = WorldClock.DefaultSecondsPerSimulationHour)
        {
            return new WorldClock(CurrentTime, secondsPerSimulationHour, SpeedMultiplier, AccumulatorSeconds);
        }

        public static WorldClockSnapshot Capture(WorldClock clock, DateTimeOffset savedAtUtc)
        {
            if (clock == null) throw new ArgumentNullException(nameof(clock));
            return new WorldClockSnapshot(clock.CurrentTime, clock.AccumulatorSeconds, clock.SpeedMultiplier, savedAtUtc);
        }
    }
}
