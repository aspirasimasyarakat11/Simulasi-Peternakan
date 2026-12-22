using System;

namespace LivestockDynasty.Core
{
    /// <summary>Immutable environmental observation from an incubator at a simulation timestamp.</summary>
    public sealed class IncubationEnvironmentReading
    {
        public Guid ReadingId { get; }
        public string IncubatorId { get; }
        public SimulationTime RecordedAt { get; }
        public double TemperatureC { get; }
        public double RelativeHumidity { get; }
        public double VentilationIndex { get; }
        public int TurnsCompletedInPrevious24Hours { get; }

        public IncubationEnvironmentReading(Guid readingId, string incubatorId, SimulationTime recordedAt,
            double temperatureC, double relativeHumidity, double ventilationIndex,
            int turnsCompletedInPrevious24Hours)
        {
            if (readingId == Guid.Empty) throw new ArgumentException("Reading ID cannot be empty.", nameof(readingId));
            if (string.IsNullOrWhiteSpace(incubatorId)) throw new ArgumentException("Incubator ID is required.", nameof(incubatorId));
            ValidateFinite(temperatureC, nameof(temperatureC));
            ValidateFinite(relativeHumidity, nameof(relativeHumidity));
            ValidateFinite(ventilationIndex, nameof(ventilationIndex));
            if (relativeHumidity < 0 || relativeHumidity > 100) throw new ArgumentOutOfRangeException(nameof(relativeHumidity));
            if (ventilationIndex < 0 || ventilationIndex > 100) throw new ArgumentOutOfRangeException(nameof(ventilationIndex));
            if (turnsCompletedInPrevious24Hours < 0) throw new ArgumentOutOfRangeException(nameof(turnsCompletedInPrevious24Hours));
            ReadingId = readingId;
            IncubatorId = incubatorId.Trim();
            RecordedAt = recordedAt;
            TemperatureC = temperatureC;
            RelativeHumidity = relativeHumidity;
            VentilationIndex = ventilationIndex;
            TurnsCompletedInPrevious24Hours = turnsCompletedInPrevious24Hours;
        }

        private static void ValidateFinite(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) throw new ArgumentOutOfRangeException(name);
        }
    }
}