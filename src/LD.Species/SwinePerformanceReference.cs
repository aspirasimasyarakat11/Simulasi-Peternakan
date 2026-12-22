using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Species
{
    public sealed class SwinePerformancePoint
    {
        public int AgeWeeks { get; }
        public double BodyWeightKg { get; }
        public double DailyGainKg { get; }
        public double DailyFeedIntakeKg { get; }
        public double FeedConversionRatio { get; }

        public SwinePerformancePoint(int ageWeeks, double bodyWeightKg,
            double dailyGainKg, double dailyFeedIntakeKg, double feedConversionRatio)
        {
            if (ageWeeks < 0) throw new ArgumentOutOfRangeException(nameof(ageWeeks));
            if (!IsFinitePositive(bodyWeightKg)) throw new ArgumentOutOfRangeException(nameof(bodyWeightKg));
            if (!IsFinitePositive(dailyGainKg)) throw new ArgumentOutOfRangeException(nameof(dailyGainKg));
            if (!IsFinitePositive(dailyFeedIntakeKg)) throw new ArgumentOutOfRangeException(nameof(dailyFeedIntakeKg));
            if (!IsFinitePositive(feedConversionRatio)) throw new ArgumentOutOfRangeException(nameof(feedConversionRatio));
            AgeWeeks = ageWeeks;
            BodyWeightKg = bodyWeightKg;
            DailyGainKg = dailyGainKg;
            DailyFeedIntakeKg = dailyFeedIntakeKg;
            FeedConversionRatio = feedConversionRatio;
        }

        private static bool IsFinitePositive(double value) =>
            !double.IsNaN(value) && !double.IsInfinity(value) && value > 0;
    }

    /// <summary>Population-level swine growth and feed benchmarks, with no interpolation between reported ages.</summary>
    public sealed class SwinePerformanceReference
    {
        private readonly SwinePerformancePoint[] _points;
        public string PopulationId { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }
        public string PopulationScope { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }
        public IReadOnlyList<SwinePerformancePoint> Points => Array.AsReadOnly(_points);

        public SwinePerformanceReference(string populationId, IEnumerable<SwinePerformancePoint> points,
            string sourceTitle, string sourceUri, string sourcePublisher, string populationScope,
            BiologicalEvidenceGrade evidenceGrade)
        {
            if (string.IsNullOrWhiteSpace(populationId)) throw new ArgumentException("Population ID is required.", nameof(populationId));
            if (points == null) throw new ArgumentNullException(nameof(points));
            if (string.IsNullOrWhiteSpace(sourceTitle) || string.IsNullOrWhiteSpace(sourcePublisher) ||
                string.IsNullOrWhiteSpace(populationScope))
                throw new ArgumentException("Performance provenance and population scope are required.");
            if (!Uri.TryCreate(sourceUri, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("A valid HTTP(S) source URI is required.", nameof(sourceUri));
            if (!Enum.IsDefined(typeof(BiologicalEvidenceGrade), evidenceGrade))
                throw new ArgumentOutOfRangeException(nameof(evidenceGrade));

            _points = points.OrderBy(x => x.AgeWeeks).ToArray();
            if (_points.Length == 0 || _points.Any(x => x == null))
                throw new ArgumentException("At least one swine performance point is required.", nameof(points));
            for (int i = 1; i < _points.Length; i++)
                if (_points[i].AgeWeeks <= _points[i - 1].AgeWeeks)
                    throw new ArgumentException("Swine performance ages must be unique and increasing.", nameof(points));

            PopulationId = populationId.Trim().ToLowerInvariant();
            SourceTitle = sourceTitle.Trim();
            SourceUri = uri.AbsoluteUri;
            SourcePublisher = sourcePublisher.Trim();
            PopulationScope = populationScope.Trim();
            EvidenceGrade = evidenceGrade;
        }

        public SwinePerformancePoint FindPoint(int ageWeeks)
        {
            if (ageWeeks < 0) throw new ArgumentOutOfRangeException(nameof(ageWeeks));
            return _points.FirstOrDefault(x => x.AgeWeeks == ageWeeks);
        }
    }

    /// <summary>
    /// Iowa State University Extension growth expectations for healthy weaned pigs of commercial
    /// genetics in a thermoneutral environment on a balanced diet; source table adapted from Carr (1998).
    /// </summary>
    public static class IowaStateCommercialSwinePerformanceFactory
    {
        private const double PoundsToKilograms = 0.45359237;
        private const string SourceTitle = "Introduction to Raising Pigs — Post-weaning Growth";
        private const string SourceUri = "https://www.porkgateway.iastate.edu/resource/introduction-raising-pigs";
        private const string PopulationScope = "US commercial-genetics weaned pigs; healthy animals, thermoneutral environment and balanced diet. Values are reasonable expectations, not a guaranteed breed-specific curve; table adapted from Carr (1998).";

        public static SwinePerformanceReference Create()
        {
            int[] weeks = { 6, 8, 10, 12, 14, 16, 18, 20, 22, 24, 26 };
            double[] weightLb = { 27, 47, 68, 90, 115, 145, 176, 210, 244, 275, 305 };
            double[] gainLbPerDay = { 0.5, 1.4, 1.5, 1.6, 1.8, 2.1, 2.2, 2.4, 2.4, 2.2, 2.2 };
            double[] feedLbPerDay = { 0.6, 1.9, 2.7, 3.6, 4.6, 5.7, 7.0, 8.4, 8.8, 9.0, 9.2 };
            double[] fcr = { 1.2, 1.4, 1.8, 2.3, 2.6, 2.7, 3.2, 3.5, 3.6, 4.1, 4.2 };

            var points = new List<SwinePerformancePoint>(weeks.Length);
            for (int i = 0; i < weeks.Length; i++)
                points.Add(new SwinePerformancePoint(weeks[i],
                    weightLb[i] * PoundsToKilograms,
                    gainLbPerDay[i] * PoundsToKilograms,
                    feedLbPerDay[i] * PoundsToKilograms,
                    fcr[i]));

            return new SwinePerformanceReference("us-commercial-genetics", points,
                SourceTitle, SourceUri, "Iowa State University Extension and Outreach / Pork Information Gateway",
                PopulationScope, BiologicalEvidenceGrade.GovernmentOrUniversity);
        }
    }
}
