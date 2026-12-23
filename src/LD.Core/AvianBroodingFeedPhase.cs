using System;

namespace LivestockDynasty.Core
{
    /// <summary>Evidence-scoped nutrient guidance for one age band; not a complete ration formulation.</summary>
    public sealed class AvianBroodingFeedPhase
    {
        public string PhaseCode { get; }
        public long StartAgeDays { get; }
        public long EndAgeDaysExclusive { get; }
        public double CrudeProteinMinPercent { get; }
        public double CrudeProteinMaxPercent { get; }
        public double? NiacinMinMgPerLb { get; }
        public bool WaterfowlSpecificFeedPreferred { get; }
        public bool AvoidMedicatedFeed { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }

        public AvianBroodingFeedPhase(string phaseCode, long startAgeDays,
            long endAgeDaysExclusive, double crudeProteinMinPercent,
            double crudeProteinMaxPercent, double? niacinMinMgPerLb,
            bool waterfowlSpecificFeedPreferred, bool avoidMedicatedFeed,
            string sourceTitle, string sourceUri, string sourcePublisher)
        {
            if (string.IsNullOrWhiteSpace(phaseCode)) throw new ArgumentException("Feed phase code is required.", nameof(phaseCode));
            if (startAgeDays < 0 || endAgeDaysExclusive <= startAgeDays)
                throw new ArgumentOutOfRangeException(nameof(startAgeDays));
            if (double.IsNaN(crudeProteinMinPercent) || double.IsInfinity(crudeProteinMinPercent) ||
                double.IsNaN(crudeProteinMaxPercent) || double.IsInfinity(crudeProteinMaxPercent) ||
                crudeProteinMinPercent < 0 || crudeProteinMaxPercent > 100 ||
                crudeProteinMinPercent > crudeProteinMaxPercent)
                throw new ArgumentOutOfRangeException(nameof(crudeProteinMinPercent));
            if (niacinMinMgPerLb.HasValue &&
                (double.IsNaN(niacinMinMgPerLb.Value) || double.IsInfinity(niacinMinMgPerLb.Value) || niacinMinMgPerLb.Value < 0))
                throw new ArgumentOutOfRangeException(nameof(niacinMinMgPerLb));
            if (string.IsNullOrWhiteSpace(sourceTitle) || string.IsNullOrWhiteSpace(sourcePublisher) ||
                !Uri.TryCreate(sourceUri, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("A named HTTP(S) evidence source and publisher are required.", nameof(sourceUri));

            PhaseCode = phaseCode.Trim().ToLowerInvariant();
            StartAgeDays = startAgeDays;
            EndAgeDaysExclusive = endAgeDaysExclusive;
            CrudeProteinMinPercent = crudeProteinMinPercent;
            CrudeProteinMaxPercent = crudeProteinMaxPercent;
            NiacinMinMgPerLb = niacinMinMgPerLb;
            WaterfowlSpecificFeedPreferred = waterfowlSpecificFeedPreferred;
            AvoidMedicatedFeed = avoidMedicatedFeed;
            SourceTitle = sourceTitle.Trim();
            SourceUri = uri.AbsoluteUri;
            SourcePublisher = sourcePublisher.Trim();
        }

        public bool IncludesAge(long ageDays) => ageDays >= StartAgeDays && ageDays < EndAgeDaysExclusive;
    }
}