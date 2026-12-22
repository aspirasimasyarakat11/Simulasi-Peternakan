using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public sealed class BaliCattleGrowthReference
    {
        public string RegionCode { get; }
        public GrowthCurve Curve { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string PopulationScope { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }

        internal BaliCattleGrowthReference(string regionCode, GrowthCurve curve,
            string sourceTitle, string sourceUri, string populationScope)
        {
            RegionCode = regionCode;
            Curve = curve;
            SourceTitle = sourceTitle;
            SourceUri = sourceUri;
            PopulationScope = populationScope;
            EvidenceGrade = BiologicalEvidenceGrade.PeerReviewed;
        }
    }

    /// <summary>
    /// Regional Bali cattle growth references derived from reported birth, 120-day,
    /// 205-day, 365-day, first-calving (~30 month), and adult (~5 year) weights.
    /// Range values are represented by midpoints and must not be treated as individual predictions.
    /// </summary>
    public static class BaliCattleGrowthProfileFactory
    {
        private const string SourceTitle = "Sapi Bali di Daerah Sumber Bibit dan Peluang Pengembangannya";
        private const string SourceUri = "https://repository.pertanian.go.id/server/api/core/bitstreams/2f91dcff-855d-41d0-8b8f-fe8f9c74e15f/content";

        public static BaliCattleGrowthReference CreateRegionalReference(string regionCode)
        {
            if (string.IsNullOrWhiteSpace(regionCode))
                throw new ArgumentException("Regional growth reference is required.", nameof(regionCode));

            string region = regionCode.Trim().ToUpperInvariant();
            double[] weights;
            string scope;
            switch (region)
            {
                case "SULAWESI-SELATAN":
                case "SULAWESI SELATAN":
                    weights = new[] { 12.5, 40d, 72.5, 108.5, 180d, 280d };
                    scope = "Bali cattle source population in South Sulawesi; birth, 120d, 205d, 365d, first-calving 30mo, adult 5y.";
                    region = "sulawesi-selatan";
                    break;
                case "NTT":
                    weights = new[] { 12.75, 46d, 78d, 117.5, 190d, 386.5 };
                    scope = "Bali cattle source population in Nusa Tenggara Timur; interval midpoints used where source reports ranges.";
                    region = "ntt";
                    break;
                case "BALI":
                    weights = new[] { 17d, 70d, 88d, 137d, 236d, 329d };
                    scope = "Bali cattle source population on Bali; reported regional values.";
                    region = "bali";
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(regionCode),
                        "Supported regional references are Bali, NTT, and Sulawesi Selatan.");
            }

            long[] agesDays = { 0, 120, 205, 365, 913, 1825 };
            var points = new GrowthCurvePoint[agesDays.Length];
            for (int i = 0; i < agesDays.Length; i++)
                points[i] = new GrowthCurvePoint(checked(agesDays[i] * 24L), weights[i]);

            return new BaliCattleGrowthReference(region,
                new GrowthCurve("bali-cattle-" + region + "-regional-reference",
                    points),
                SourceTitle, SourceUri, scope);
        }
    }
}