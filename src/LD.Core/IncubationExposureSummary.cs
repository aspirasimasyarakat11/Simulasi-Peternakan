using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Aggregates recorded sensor samples only. It deliberately does not estimate exposure
    /// duration between samples or infer embryo survival from sparse telemetry.
    /// </summary>
    public sealed class IncubationExposureSummary
    {
        private readonly Dictionary<string, int> _deviationCounts;
        public int SampleCount { get; }
        public int WithinEnvelopeCount { get; }
        public int OutsideEnvelopeCount => SampleCount - WithinEnvelopeCount;
        public SimulationTime? FirstReadingAt { get; }
        public SimulationTime? LastReadingAt { get; }
        public IReadOnlyDictionary<string, int> DeviationCounts => _deviationCounts;

        internal IncubationExposureSummary(IReadOnlyList<IncubationAssessment> assessments,
            IReadOnlyList<IncubationEnvironmentReading> readings)
        {
            if (assessments == null) throw new ArgumentNullException(nameof(assessments));
            if (readings == null) throw new ArgumentNullException(nameof(readings));
            if (assessments.Count != readings.Count) throw new ArgumentException("Assessment and reading counts must match.");
            SampleCount = assessments.Count;
            WithinEnvelopeCount = assessments.Count(x => x.IsWithinConfiguredEnvelope);
            FirstReadingAt = readings.Count == 0 ? (SimulationTime?)null : readings[0].RecordedAt;
            LastReadingAt = readings.Count == 0 ? (SimulationTime?)null : readings[readings.Count - 1].RecordedAt;
            _deviationCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var assessment in assessments)
                foreach (var deviation in assessment.Deviations)
                    _deviationCounts[deviation] = _deviationCounts.TryGetValue(deviation, out var count) ? count + 1 : 1;
        }
    }
}