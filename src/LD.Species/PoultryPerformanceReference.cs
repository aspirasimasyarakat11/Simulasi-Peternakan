using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Species
{
    public sealed class PoultryPerformancePoint
    {
        public int AgeDays { get; }
        public double BodyWeightKg { get; }
        public double MinimumWeightKg { get; }
        public double MaximumWeightKg { get; }
        public double? DailyFeedIntakeKg { get; }
        public double? CumulativeFeedIntakeKg { get; }
        public double? FeedConversionRatio { get; }

        public PoultryPerformancePoint(int ageDays, double bodyWeightKg,
            double? dailyFeedIntakeKg, double? cumulativeFeedIntakeKg,
            double? feedConversionRatio, double? minimumWeightKg = null,
            double? maximumWeightKg = null)
        {
            if (ageDays < 0) throw new ArgumentOutOfRangeException(nameof(ageDays));
            if (!IsFinitePositive(bodyWeightKg)) throw new ArgumentOutOfRangeException(nameof(bodyWeightKg));
            double minimum = minimumWeightKg ?? bodyWeightKg;
            double maximum = maximumWeightKg ?? bodyWeightKg;
            if (!IsFinitePositive(minimum) || !IsFinitePositive(maximum) ||
                minimum > bodyWeightKg || maximum < bodyWeightKg || minimum > maximum)
                throw new ArgumentOutOfRangeException(nameof(minimumWeightKg), "Weight range must contain the mean body weight.");
            if (dailyFeedIntakeKg.HasValue && !IsFiniteNonNegative(dailyFeedIntakeKg.Value))
                throw new ArgumentOutOfRangeException(nameof(dailyFeedIntakeKg));
            if (cumulativeFeedIntakeKg.HasValue && !IsFiniteNonNegative(cumulativeFeedIntakeKg.Value))
                throw new ArgumentOutOfRangeException(nameof(cumulativeFeedIntakeKg));
            if (feedConversionRatio.HasValue && !IsFinitePositive(feedConversionRatio.Value))
                throw new ArgumentOutOfRangeException(nameof(feedConversionRatio));
            AgeDays = ageDays;
            BodyWeightKg = bodyWeightKg;
            MinimumWeightKg = minimum;
            MaximumWeightKg = maximum;
            DailyFeedIntakeKg = dailyFeedIntakeKg;
            CumulativeFeedIntakeKg = cumulativeFeedIntakeKg;
            FeedConversionRatio = feedConversionRatio;
        }

        private static bool IsFinitePositive(double value) =>
            !double.IsNaN(value) && !double.IsInfinity(value) && value > 0;
        private static bool IsFiniteNonNegative(double value) =>
            !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0;
    }

    /// <summary>
    /// Exact daily performance objectives for a defined poultry strain and management scope.
    /// No unsupported ages are interpolated or extrapolated by this reference object.
    /// </summary>
    public sealed class PoultryPerformanceReference
    {
        private readonly PoultryPerformancePoint[] _points;
        public string SpeciesCode { get; }
        public string BreedId { get; }
        public string SexScope { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }
        public string PopulationScope { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }
        public IReadOnlyList<PoultryPerformancePoint> Points => Array.AsReadOnly(_points);

        public PoultryPerformanceReference(string speciesCode, string breedId, string sexScope,
            IEnumerable<PoultryPerformancePoint> points, string sourceTitle, string sourceUri,
            string sourcePublisher, string populationScope, BiologicalEvidenceGrade evidenceGrade)
        {
            if (speciesCode != "chicken" && speciesCode != "duck")
                throw new ArgumentException("Poultry species code must be chicken or duck.", nameof(speciesCode));
            if (string.IsNullOrWhiteSpace(breedId) || string.IsNullOrWhiteSpace(sexScope))
                throw new ArgumentException("Breed ID and sex scope are required.");
            if (points == null) throw new ArgumentNullException(nameof(points));
            if (string.IsNullOrWhiteSpace(sourceTitle) || string.IsNullOrWhiteSpace(sourcePublisher) ||
                string.IsNullOrWhiteSpace(populationScope))
                throw new ArgumentException("Performance provenance and population scope are required.");
            if (!Uri.TryCreate(sourceUri, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("A valid HTTP(S) source URI is required.", nameof(sourceUri));
            if (!Enum.IsDefined(typeof(BiologicalEvidenceGrade), evidenceGrade))
                throw new ArgumentOutOfRangeException(nameof(evidenceGrade));

            _points = points.OrderBy(x => x.AgeDays).ToArray();
            if (_points.Length == 0 || _points.Any(x => x == null))
                throw new ArgumentException("At least one performance point is required.", nameof(points));
            for (int i = 1; i < _points.Length; i++)
                if (_points[i].AgeDays <= _points[i - 1].AgeDays)
                    throw new ArgumentException("Performance ages must be unique and strictly increasing.", nameof(points));

            SpeciesCode = speciesCode;
            BreedId = breedId.Trim().ToLowerInvariant();
            SexScope = sexScope.Trim();
            SourceTitle = sourceTitle.Trim();
            SourceUri = uri.AbsoluteUri;
            SourcePublisher = sourcePublisher.Trim();
            PopulationScope = populationScope.Trim();
            EvidenceGrade = evidenceGrade;
        }

        public PoultryPerformancePoint FindPoint(int ageDays)
        {
            if (ageDays < 0) throw new ArgumentOutOfRangeException(nameof(ageDays));
            return _points.FirstOrDefault(x => x.AgeDays == ageDays);
        }
    }

    /// <summary>
    /// Seasonal weight targets for Pekin ducks, averaging the Cherry Valley and Orvia strains.
    /// The mean is calculated across four seasonal curves; the min/max retain the published
    /// seasonal range instead of disguising it as a statistical standard deviation.
    /// </summary>
    public static class PekinDuckGrowthReferenceFactory
    {
        private const string SourceTitle = "Peking Duck Fattening — Weight Development Over the Year";
        private const string SourceUri = "https://www.fokus-tierwohl.de/en/gefluegel/fachinformationen-wassergefluegel/01-pekingentenmast/druckversion";
        private const string PopulationScope = "Seasonal average weight targets for Cherry Valley and Orvia Pekin strains, Duck-Tec Brüterei GmbH data (May 2023); mixed-sex strain/season summary, not a single-farm individual growth curve.";

        public static PoultryPerformanceReference Create()
        {
            var points = new[]
            {
                new PoultryPerformancePoint(0, 0.05525, null, null, null, 0.055, 0.056),
                new PoultryPerformancePoint(7, 0.24825, null, null, null, 0.238, 0.264),
                new PoultryPerformancePoint(14, 0.71575, null, null, null, 0.702, 0.730),
                new PoultryPerformancePoint(21, 1.36250, null, null, null, 1.335, 1.386),
                new PoultryPerformancePoint(28, 2.10600, null, null, null, 2.085, 2.130),
                new PoultryPerformancePoint(32, 2.45250, null, null, null, 2.350, 2.500),
                new PoultryPerformancePoint(35, 2.76575, null, null, null, 2.678, 2.807),
                new PoultryPerformancePoint(42, 3.21750, null, null, null, 3.082, 3.331)
            };
            return new PoultryPerformanceReference("duck", "pekin",
                "Mixed-sex seasonal strain targets", points, SourceTitle, SourceUri,
                "Netzwerk Fokus Tierwohl; underlying data from Duck-Tec Brüterei GmbH (May 2023)",
                PopulationScope, BiologicalEvidenceGrade.IndustryReference);
        }
    }

    /// <summary>
    /// Aviagen Ross 308 / Ross 308 FF as-hatched performance objectives, 2022 edition.
    /// Values are transcribed from the metric table; grams are converted to kilograms.
    /// </summary>
    public static class Ross308BroilerPerformanceFactory
    {
        private const string SourceTitle = "ROSS 308/308 FF BROILER: Performance Objectives (2022)";
        private const string SourceUri = "https://en.aviagen.com/assets/Tech_Center/Ross_Broiler/RossxRoss308-BroilerPerformanceObjectives2022-EN.pdf";
        private const string PopulationScope = "Ross 308 / Ross 308 FF as-hatched performance objectives under good management and recommended nutrient levels. On-farm body weight includes feed in the intestinal tract; feed consumption is per living bird; FCR includes placement weight and excludes mortality.";

        public static PoultryPerformanceReference CreateAsHatched()
        {
            int[] weights = {
                44,62,81,102,125,151,181,213,249,288,330,376,425,477,533,592,655,720,789,
                860,935,1012,1092,1174,1258,1345,1434,1524,1616,1710,1805,1901,1999,2097,
                2196,2296,2396,2496,2597,2697,2798,2898,2998,3097,3197,3295,3393,3490,
                3586,3681,3776,3869,3961,4052,4142,4230,4318
            };
            int?[] dailyFeed = {
                null,null,16,20,24,27,31,35,39,44,48,52,57,62,67,72,77,83,88,94,100,
                105,111,117,122,128,134,139,145,150,156,161,166,171,176,180,185,189,
                193,197,201,204,207,211,213,216,219,221,223,225,227,229,230,231,233,233,234
            };
            int?[] cumulativeFeed = {
                null,12,28,48,72,100,131,166,206,249,297,349,406,468,535,608,685,768,
                856,950,1050,1155,1266,1383,1505,1633,1767,1907,2051,2202,2357,2518,
                2684,2855,3031,3211,3396,3584,3777,3974,4175,4379,4586,4797,5010,
                5226,5445,5666,5890,6115,6342,6571,6801,7032,7265,7498,7733
            };
            double?[] fcr = {
                null,0.196,0.352,0.476,0.577,0.658,0.724,0.780,0.826,0.865,0.900,
                0.930,0.957,0.982,1.005,1.026,1.047,1.066,1.086,1.105,1.123,1.142,
                1.160,1.178,1.196,1.214,1.233,1.251,1.269,1.288,1.306,1.325,1.343,
                1.362,1.381,1.399,1.418,1.437,1.456,1.474,1.493,1.512,1.531,1.550,
                1.569,1.587,1.606,1.625,1.644,1.663,1.681,1.700,1.719,1.738,1.756,1.775,1.793
            };

            var points = new List<PoultryPerformancePoint>(weights.Length);
            for (int day = 0; day < weights.Length; day++)
            {
                points.Add(new PoultryPerformancePoint(day, weights[day] / 1000.0,
                    dailyFeed[day].HasValue ? dailyFeed[day].Value / 1000.0 : (double?)null,
                    cumulativeFeed[day].HasValue ? cumulativeFeed[day].Value / 1000.0 : (double?)null,
                    fcr[day]));
            }

            return new PoultryPerformanceReference("chicken", "ross-308",
                "As-hatched / mixed-sex objectives", points, SourceTitle, SourceUri,
                "Aviagen", PopulationScope, BiologicalEvidenceGrade.IndustryReference);
        }
    }
}
