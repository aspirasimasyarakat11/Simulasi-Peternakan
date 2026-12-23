using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum SaperaMilkMarkerStatus
    {
        AssociatedHigherMilkComponentYield = 0,
        OtherObservedGenotype = 1,
        NotObservedInStudy = 2
    }

    public sealed class SaperaMilkMarkerReference
    {
        private readonly ReadOnlyDictionary<string, double> _frequencies;
        private readonly string[] _associatedComponents;

        public string LocusId { get; }
        public string FavorableGenotype { get; }
        public IReadOnlyDictionary<string, double> GenotypeFrequencies => _frequencies;
        public IReadOnlyList<string> AssociatedMilkComponents => Array.AsReadOnly(_associatedComponents);
        public string EffectSummary { get; }
        public int SampleSize { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }
        public string PopulationScope { get; }

        internal SaperaMilkMarkerReference(string locusId, string favorableGenotype,
            IDictionary<string, double> frequencies, IEnumerable<string> components,
            string effectSummary, int sampleSize, string sourceTitle, string sourceUri,
            string sourcePublisher, string populationScope)
        {
            if (string.IsNullOrWhiteSpace(locusId) || string.IsNullOrWhiteSpace(favorableGenotype))
                throw new ArgumentException("Marker locus and favorable genotype are required.");
            if (frequencies == null || frequencies.Count == 0 ||
                frequencies.Any(x => string.IsNullOrWhiteSpace(x.Key) || double.IsNaN(x.Value) ||
                    double.IsInfinity(x.Value) || x.Value < 0 || x.Value > 1))
                throw new ArgumentException("Genotype frequencies must be valid proportions.", nameof(frequencies));
            if (Math.Abs(frequencies.Values.Sum() - 1d) > 0.000001d)
                throw new ArgumentException("Genotype frequencies must sum to one.", nameof(frequencies));
            if (!frequencies.ContainsKey(favorableGenotype))
                throw new ArgumentException("Favorable genotype must exist in the reference frequency table.", nameof(favorableGenotype));
            if (components == null) throw new ArgumentNullException(nameof(components));
            _associatedComponents = components.Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (_associatedComponents.Length == 0) throw new ArgumentException("At least one milk component is required.", nameof(components));
            if (sampleSize <= 0) throw new ArgumentOutOfRangeException(nameof(sampleSize));
            if (string.IsNullOrWhiteSpace(effectSummary) || string.IsNullOrWhiteSpace(sourceTitle) ||
                string.IsNullOrWhiteSpace(sourcePublisher) || string.IsNullOrWhiteSpace(populationScope))
                throw new ArgumentException("Effect and source metadata are required.");
            if (!Uri.TryCreate(sourceUri, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("A valid HTTP(S) source URI is required.", nameof(sourceUri));

            LocusId = locusId.Trim();
            FavorableGenotype = favorableGenotype.Trim().ToUpperInvariant();
            _frequencies = new ReadOnlyDictionary<string, double>(
                frequencies.ToDictionary(x => x.Key.Trim().ToUpperInvariant(), x => x.Value, StringComparer.Ordinal));
            EffectSummary = effectSummary.Trim();
            SampleSize = sampleSize;
            SourceTitle = sourceTitle.Trim();
            SourceUri = uri.AbsoluteUri;
            SourcePublisher = sourcePublisher.Trim();
            EvidenceGrade = BiologicalEvidenceGrade.PeerReviewed;
            PopulationScope = populationScope.Trim();
        }
    }

    public static class SaperaMilkMarkerReferenceFactory
    {
        private const string Title = "Association of CSN1S1 gene polymorphism on milk components of the Indonesian local PE cross-dairy goats";
        private const string Uri = "https://pmc.ncbi.nlm.nih.gov/articles/PMC12186797/";
        private const string Publisher = "Anggraini et al. (2025), Journal of Advanced Veterinary and Animal Research 12(1):222–230; IPB University and Research Center for Animal Husbandry, BRIN";
        private const string Scope = "65 Sapera does; 50% Saanen and 50% Peranakan Etawah; Dairy Goat Research Station, IRIAP Ciawi, Bogor; observations 2021–2023. These are study associations, not individual yield guarantees.";

        public static IReadOnlyList<SaperaMilkMarkerReference> CreateAll()
        {
            return new[]
            {
                new SaperaMilkMarkerReference("CSN1S1_g10098", "CC",
                    new Dictionary<string, double> { ["CC"] = 0.77, ["CG"] = 0.23, ["GG"] = 0.00 },
                    new[] { "protein", "fat", "lactose", "solid-non-fat" },
                    "CC does were associated with 36.2%–39.8% higher daily yields of protein, fat, lactose, and solid-non-fat than CG does in this study.",
                    65, Title, Uri, Publisher, Scope),
                new SaperaMilkMarkerReference("CSN1S1_g10181", "AT",
                    new Dictionary<string, double> { ["AA"] = 0.15, ["AT"] = 0.03, ["TT"] = 0.82 },
                    new[] { "protein", "fat", "lactose", "solid-non-fat" },
                    "AT does were associated with higher milk-component yields than AA by 3.63%–13.07% and than TT by 1.85%–10.68% in this study.",
                    65, Title, Uri, Publisher, Scope)
            };
        }
    }

    public sealed class SaperaMilkMarkerResult
    {
        public string LocusId { get; }
        public string ObservedGenotype { get; }
        public SaperaMilkMarkerStatus Status { get; }
        public double ObservedGenotypeFrequency { get; }
        public string EffectSummary { get; }
        public IReadOnlyList<string> AssociatedMilkComponents { get; }
        public int ReferenceSampleSize { get; }

        internal SaperaMilkMarkerResult(SaperaMilkMarkerReference reference,
            string observedGenotype, SaperaMilkMarkerStatus status, double frequency)
        {
            LocusId = reference.LocusId;
            ObservedGenotype = observedGenotype;
            Status = status;
            ObservedGenotypeFrequency = frequency;
            EffectSummary = reference.EffectSummary;
            AssociatedMilkComponents = reference.AssociatedMilkComponents;
            ReferenceSampleSize = reference.SampleSize;
        }
    }

    public sealed class SaperaMilkGeneticAssessment
    {
        public AnimalId AnimalId { get; }
        public IReadOnlyList<SaperaMilkMarkerResult> Markers { get; }

        internal SaperaMilkGeneticAssessment(AnimalId animalId, IEnumerable<SaperaMilkMarkerResult> markers)
        {
            AnimalId = animalId;
            Markers = Array.AsReadOnly(markers.ToArray());
        }
    }

    /// <summary>
    /// Interprets two published CSN1S1 marker associations in Sapera does. It deliberately
    /// does not turn association percentages into predicted litres or breeding values.
    /// </summary>
    public sealed class SaperaMilkMarkerAssessmentEngine
    {
        public SaperaMilkGeneticAssessment Assess(AnimalIdentity animal, GenotypeProfile genotype)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (genotype == null) throw new ArgumentNullException(nameof(genotype));
            if (animal.SpeciesCode != "goat" || animal.Sex != AnimalSex.Female ||
                !string.Equals(animal.BreedId, "sapera", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Sapera milk marker assessment requires a female Sapera goat.");
            if (genotype.SpeciesCode != "goat" || genotype.AnimalId != animal.Id)
                throw new InvalidOperationException("Genotype owner and species must match the Sapera identity.");

            var results = new List<SaperaMilkMarkerResult>();
            foreach (var reference in SaperaMilkMarkerReferenceFactory.CreateAll())
            {
                LocusGenotype locus;
                try { locus = genotype.GetLocus(reference.LocusId); }
                catch (KeyNotFoundException ex)
                {
                    throw new InvalidOperationException("Sapera genotype is missing required marker " + reference.LocusId, ex);
                }

                string observed = CanonicalGenotype(locus);
                if (!reference.GenotypeFrequencies.TryGetValue(observed, out var frequency))
                    throw new InvalidOperationException("Observed allele combination is not present in the reference table for " + reference.LocusId + ".");

                var status = observed == reference.FavorableGenotype
                    ? SaperaMilkMarkerStatus.AssociatedHigherMilkComponentYield
                    : frequency <= 0
                        ? SaperaMilkMarkerStatus.NotObservedInStudy
                        : SaperaMilkMarkerStatus.OtherObservedGenotype;

                results.Add(new SaperaMilkMarkerResult(reference, observed, status, frequency));
            }

            return new SaperaMilkGeneticAssessment(animal.Id, results);
        }

        private static string CanonicalGenotype(LocusGenotype locus)
        {
            return string.CompareOrdinal(locus.MaternalAllele, locus.PaternalAllele) <= 0
                ? locus.MaternalAllele.ToUpperInvariant() + locus.PaternalAllele.ToUpperInvariant()
                : locus.PaternalAllele.ToUpperInvariant() + locus.MaternalAllele.ToUpperInvariant();
        }
    }
}
