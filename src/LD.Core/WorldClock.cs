using System;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Fixed-step simulation clock. One simulation step represents one in-game hour.
    /// The caller owns persistence of CurrentTime and AccumulatorSeconds.
    /// </summary>
    public sealed class WorldClock
    {
        public const double DefaultSecondsPerSimulationHour = 60.0;
        public const int DefaultMaxCatchUpHours = 24;

        private double _accumulatorSeconds;

        public SimulationTime CurrentTime { get; private set; }
        public double SecondsPerSimulationHour { get; }
        public double SpeedMultiplier { get; private set; }
        public double AccumulatorSeconds => _accumulatorSeconds;

        public event Action<SimulationTime> HourAdvanced;

        public WorldClock(SimulationTime initialTime, double secondsPerSimulationHour = DefaultSecondsPerSimulationHour,
            double speedMultiplier = 1.0, double accumulatorSeconds = 0.0)
        {
            if (secondsPerSimulationHour <= 0 || double.IsNaN(secondsPerSimulationHour) || double.IsInfinity(secondsPerSimulationHour))
                throw new ArgumentOutOfRangeException(nameof(secondsPerSimulationHour));
            if (speedMultiplier < 0 || double.IsNaN(speedMultiplier) || double.IsInfinity(speedMultiplier))
                throw new ArgumentOutOfRangeException(nameof(speedMultiplier));
            if (accumulatorSeconds < 0 || double.IsNaN(accumulatorSeconds) || double.IsInfinity(accumulatorSeconds))
                throw new ArgumentOutOfRangeException(nameof(accumulatorSeconds));

            CurrentTime = initialTime;
            SecondsPerSimulationHour = secondsPerSimulationHour;
            SpeedMultiplier = speedMultiplier;
            _accumulatorSeconds = accumulatorSeconds;
        }

        public void SetSpeed(double multiplier)
        {
            if (multiplier < 0 || double.IsNaN(multiplier) || double.IsInfinity(multiplier))
                throw new ArgumentOutOfRangeException(nameof(multiplier));
            SpeedMultiplier = multiplier;
        }

        /// <summary>Accumulates real elapsed seconds and advances at most maxCatchUpHours.</summary>
        public int AdvanceRealSeconds(double elapsedSeconds, int maxCatchUpHours = DefaultMaxCatchUpHours)
        {
            if (elapsedSeconds < 0 || double.IsNaN(elapsedSeconds) || double.IsInfinity(elapsedSeconds))
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
            if (maxCatchUpHours < 1) throw new ArgumentOutOfRangeException(nameof(maxCatchUpHours));

            _accumulatorSeconds += elapsedSeconds * SpeedMultiplier;
            int advanced = 0;
            while (_accumulatorSeconds >= SecondsPerSimulationHour && advanced < maxCatchUpHours)
            {
                _accumulatorSeconds -= SecondsPerSimulationHour;
                AdvanceOneHour();
                advanced++;
            }
            return advanced;
        }

        public void AdvanceHours(long hours)
        {
            if (hours < 0) throw new ArgumentOutOfRangeException(nameof(hours));
            for (long i = 0; i < hours; i++) AdvanceOneHour();
        }

        private void AdvanceOneHour()
        {
            CurrentTime = CurrentTime.AddHours(1);
            HourAdvanced?.Invoke(CurrentTime);
        }
    }
}
