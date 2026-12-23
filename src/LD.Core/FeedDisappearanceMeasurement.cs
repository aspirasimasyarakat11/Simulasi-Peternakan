using System;

namespace LivestockDynasty.Core
{
    /// <summary>Measured refused and spilled amounts for one offered ration line.</summary>
    public sealed class FeedDisappearanceMeasurement
    {
        public int LineNumber { get; }
        public double RefusedKgAsFed { get; }
        public double SpilledKgAsFed { get; }
        public bool AllRefusalsAndSpillageMeasured { get; }

        public FeedDisappearanceMeasurement(int lineNumber, double refusedKgAsFed,
            double spilledKgAsFed, bool allRefusalsAndSpillageMeasured)
        {
            if (lineNumber < 0) throw new ArgumentOutOfRangeException(nameof(lineNumber));
            ValidateNonNegative(refusedKgAsFed, nameof(refusedKgAsFed));
            ValidateNonNegative(spilledKgAsFed, nameof(spilledKgAsFed));
            LineNumber = lineNumber;
            RefusedKgAsFed = refusedKgAsFed;
            SpilledKgAsFed = spilledKgAsFed;
            AllRefusalsAndSpillageMeasured = allRefusalsAndSpillageMeasured;
        }

        private static void ValidateNonNegative(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}
