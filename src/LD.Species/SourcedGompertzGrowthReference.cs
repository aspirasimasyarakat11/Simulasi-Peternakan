using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// A sourced Gompertz population model with an explicit supported observation window.
    /// It must not be interpreted as a deterministic individual target or extrapolated
    /// beyond the ages observed in the source study.
    /// </summary>
    public sealed class SourcedGompertzGrowthReference
    {
        public string SpeciesCode { get; }
        public string BreedId { get; }
        public string SexScope { get; }
        public double AsymptoteKg { get; }
        public double ShapeParameter { get; }
        public double RatePerDay { get; }
        public long MinimumAgeDays { get; }
        public long MaximumAgeDays { get; }
        public double InflectionAgeDays { get; }
        public double InflectionWeightKg { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }
        public string PopulationScope { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }

        public SourcedGompertzGrowthReference(string speciesCode, string breedId, string sexScope,
            double asymptoteKg, double shapeParameter, double ratePerDay,
            long minimumAgeDays, long maximumAgeDays, string sourceTitle, string sourceUri,
            string sourcePublisher, string populationScope, BiologicalEvidenceGrade evidenceGrade)
        {
            if (!SpeciesCodeRules.IsPlayable(speciesCode))
                throw new ArgumentException("Playable species code is required.", nameof(speciesCode));
            if (string.IsNullOrWhiteSpace(breedId) || string.IsNullOrWhiteSpace(sexScope))
                throw new ArgumentException("Breed ID and sex scope are required.");
            if (!IsPositiveFinite(asymptoteKg)) throw new ArgumentOutOfRangeException(nameof(asymptoteKg));
            if (!IsPositiveFinite(shapeParameter)) throw new ArgumentOutOfRangeException(nameof(shapeParameter));
            if (!IsPositiveFinite(ratePerDay)) throw new ArgumentOutOfRangeException(nameof(ratePerDay));
            if (minimumAgeDays < 0 || maximumAgeDays <= minimumAgeDays)
                throw new ArgumentOutOfRangeException(nameof(maximumAgeDays));
            if (string.IsNullOrWhiteSpace(sourceTitle) || string.IsNullOrWhiteSpace(sourcePublisher) ||
                string.IsNullOrWhiteSpace(populationScope))
                throw new ArgumentException("Growth reference provenance and population scope are required.");
            if (!Uri.TryCreate(sourceUri, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("A valid HTTP(S) source URI is required.", nameof(sourceUri));
            if (!Enum.IsDefined(typeof(BiologicalEvidenceGrade), evidenceGrade))
                throw new ArgumentOutOfRangeException(nameof(evidenceGrade));

            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            BreedId = breedId.Trim().ToLowerInvariant();
            SexScope = sexScope.Trim();
            AsymptoteKg = asymptoteKg;
            ShapeParameter = shapeParameter;
            RatePerDay = ratePerDay;
            MinimumAgeDays = minimumAgeDays;
            MaximumAgeDays = maximumAgeDays;
            InflectionAgeDays = Math.Log(shapeParameter) / ratePerDay;
            InflectionWeightKg = asymptoteKg / Math.E;
            SourceTitle = sourceTitle.Trim();
            SourceUri = uri.AbsoluteUri;
            SourcePublisher = sourcePublisher.Trim();
            PopulationScope = populationScope.Trim();
            EvidenceGrade = evidenceGrade;
        }

        public double GetExpectedWeightKg(long ageDays)
        {
            if (ageDays < MinimumAgeDays || ageDays > MaximumAgeDays)
                throw new ArgumentOutOfRangeException(nameof(ageDays),
                    "Age is outside the source study's supported observation window.");
            return AsymptoteKg * Math.Exp(-ShapeParameter * Math.Exp(-RatePerDay * ageDays));
        }

        private static bool IsPositiveFinite(double value) =>
            !double.IsNaN(value) && !double.IsInfinity(value) && value > 0;
    }

    public static class LocalWhiteMuscovyGrowthReferenceFactory
    {
        public static SourcedGompertzGrowthReference Create()
        {
            return new SourcedGompertzGrowthReference(
                "duck", "local-white-muscovy", "Unsexed population",
                2.59130, 3.8636, 0.0272, 0, 112,
                "The growth of local white muscovy during starter and grower periods",
                "https://doi.org/10.14334/jitv.v22i2.1615",
                "Jurnal Ilmu Ternak dan Veteriner, 22(2), 63–67 (2017)",
                "168 unsexed local white Muscovy ducks at the Indonesian Research Institute for Animal Production, Ciawi, Bogor; observed from day-old duck through 112 days. Gompertz model fitted to this population; not a common-duck or universal Muscovy standard.",
                BiologicalEvidenceGrade.PeerReviewed);
        }
    }
}
