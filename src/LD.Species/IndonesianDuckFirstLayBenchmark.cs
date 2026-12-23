using System;
using System.Collections.Generic;
using System.Linq;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Direction-specific Indonesian duck genotype reference from a controlled early-laying
    /// comparison. Values are group means, not guaranteed individual targets.
    /// </summary>
    public sealed class DuckFirstLayPerformanceReference
    {
        public string BreedId { get; }
        public string GenotypeCode { get; }
        public string SireBreedId { get; }
        public string DamBreedId { get; }
        public double MeanAgeAtFirstLayWeeks { get; }
        public double MeanFirstEggWeightGrams { get; }
        public double MeanBodyWeightAtFirstLayGrams { get; }
        public double MeanEggsInFirstThreeMonths { get; }
        public int SampleSize { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }
        public string PopulationScope { get; }

        public DuckFirstLayPerformanceReference(string breedId, string genotypeCode,
            string sireBreedId, string damBreedId, double ageWeeks, double firstEggWeightGrams,
            double bodyWeightGrams, double firstThreeMonthEggs, int sampleSize,
            string sourceTitle, string sourceUri, string sourcePublisher,
            BiologicalEvidenceGrade evidenceGrade, string populationScope)
        {
            if (string.IsNullOrWhiteSpace(breedId) || string.IsNullOrWhiteSpace(genotypeCode) ||
                string.IsNullOrWhiteSpace(sireBreedId) || string.IsNullOrWhiteSpace(damBreedId))
                throw new ArgumentException("Breed and parental genotype identifiers are required.");
            if (!IsFinitePositive(ageWeeks) || !IsFinitePositive(firstEggWeightGrams) ||
                !IsFinitePositive(bodyWeightGrams) || !IsFinitePositive(firstThreeMonthEggs))
                throw new ArgumentOutOfRangeException(nameof(ageWeeks));
            if (sampleSize <= 0) throw new ArgumentOutOfRangeException(nameof(sampleSize));
            if (string.IsNullOrWhiteSpace(sourceTitle) || string.IsNullOrWhiteSpace(sourcePublisher) ||
                string.IsNullOrWhiteSpace(populationScope))
                throw new ArgumentException("Source and population scope are required.");
            if (!Uri.TryCreate(sourceUri, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("A valid HTTP(S) source URI is required.", nameof(sourceUri));
            if (evidenceGrade != BiologicalEvidenceGrade.PeerReviewed)
                throw new ArgumentException("The early-laying comparison must retain its peer-reviewed evidence grade.", nameof(evidenceGrade));

            BreedId = breedId.Trim().ToLowerInvariant();
            GenotypeCode = genotypeCode.Trim().ToUpperInvariant();
            SireBreedId = sireBreedId.Trim().ToLowerInvariant();
            DamBreedId = damBreedId.Trim().ToLowerInvariant();
            MeanAgeAtFirstLayWeeks = ageWeeks;
            MeanFirstEggWeightGrams = firstEggWeightGrams;
            MeanBodyWeightAtFirstLayGrams = bodyWeightGrams;
            MeanEggsInFirstThreeMonths = firstThreeMonthEggs;
            SampleSize = sampleSize;
            SourceTitle = sourceTitle.Trim();
            SourceUri = uri.AbsoluteUri;
            SourcePublisher = sourcePublisher.Trim();
            EvidenceGrade = evidenceGrade;
            PopulationScope = populationScope.Trim();
        }

        private static bool IsFinitePositive(double value) =>
            !double.IsNaN(value) && !double.IsInfinity(value) && value > 0;
    }

    public static class IndonesianDuckFirstLayReferenceFactory
    {
        private const string Title = "Reciprocal crosses between Alabio and Mojosari ducks: early egg production";
        private const string Uri = "https://download.garuda.kemdikbud.go.id/article.php?article=1193067&title=Reciprocal+crosses+between+Alabio+and+Mojosari+ducks++early+egg+production&val=7168";
        private const string Publisher = "Prasetyo & Susanti, Balai Penelitian Ternak; Jurnal Ilmu Ternak dan Veteriner 5(4), 2000";
        private const string Scope = "50 ducks per genotype; individual cages; 3 months of early egg-production observation; layer feed 20% crude protein and 3,000 kcal ME/kg. Group means from one Indonesian study, not universal breed standards.";

        public static IReadOnlyList<DuckFirstLayPerformanceReference> CreateAll()
        {
            return new[]
            {
                Create("alabio", "AA", "alabio", "alabio", 24.27, 56.39, 1906, 66.14),
                Create("mojosari", "MM", "mojosari", "mojosari", 24.53, 53.69, 1616, 66.76),
                Create("alabio-mojosari-am", "AM", "alabio", "mojosari", 23.07, 56.07, 1741, 61.47),
                Create("mojosari-alabio-ma", "MA", "mojosari", "alabio", 21.87, 56.66, 1803, 74.22)
            };
        }

        public static DuckFirstLayPerformanceReference FindByBreedId(string breedId)
        {
            if (string.IsNullOrWhiteSpace(breedId)) throw new ArgumentException("Breed ID is required.", nameof(breedId));
            return CreateAll().SingleOrDefault(x => x.BreedId == breedId.Trim().ToLowerInvariant());
        }

        private static DuckFirstLayPerformanceReference Create(string breedId, string genotype,
            string sire, string dam, double ageWeeks, double eggWeight, double bodyWeight,
            double firstThreeMonthEggs)
        {
            return new DuckFirstLayPerformanceReference(breedId, genotype, sire, dam,
                ageWeeks, eggWeight, bodyWeight, firstThreeMonthEggs, 50,
                Title, Uri, Publisher, BiologicalEvidenceGrade.PeerReviewed, Scope);
        }
    }

    public sealed class DuckFirstLayBenchmarkAssessment
    {
        public AnimalId DuckId { get; }
        public string GenotypeCode { get; }
        public double ObservedAgeWeeks { get; }
        public double ReferenceMeanAgeWeeks { get; }
        public double AgeDifferenceWeeks { get; }
        public double ObservedBodyWeightGrams { get; }
        public double ReferenceMeanBodyWeightGrams { get; }
        public double BodyWeightDifferenceGrams { get; }
        public double ObservedFirstEggWeightGrams { get; }
        public double ReferenceMeanFirstEggWeightGrams { get; }
        public double FirstEggWeightDifferenceGrams { get; }
        public double ReferenceMeanEggsInFirstThreeMonths { get; }
        public int ReferenceSampleSize { get; }

        internal DuckFirstLayBenchmarkAssessment(AnimalId duckId, string genotypeCode,
            double observedAgeWeeks, DuckFirstLayPerformanceReference reference,
            double bodyWeightGrams, double firstEggWeightGrams)
        {
            DuckId = duckId;
            GenotypeCode = genotypeCode;
            ObservedAgeWeeks = observedAgeWeeks;
            ReferenceMeanAgeWeeks = reference.MeanAgeAtFirstLayWeeks;
            AgeDifferenceWeeks = observedAgeWeeks - reference.MeanAgeAtFirstLayWeeks;
            ObservedBodyWeightGrams = bodyWeightGrams;
            ReferenceMeanBodyWeightGrams = reference.MeanBodyWeightAtFirstLayGrams;
            BodyWeightDifferenceGrams = bodyWeightGrams - reference.MeanBodyWeightAtFirstLayGrams;
            ObservedFirstEggWeightGrams = firstEggWeightGrams;
            ReferenceMeanFirstEggWeightGrams = reference.MeanFirstEggWeightGrams;
            FirstEggWeightDifferenceGrams = firstEggWeightGrams - reference.MeanFirstEggWeightGrams;
            ReferenceMeanEggsInFirstThreeMonths = reference.MeanEggsInFirstThreeMonths;
            ReferenceSampleSize = reference.SampleSize;
        }
    }

    /// <summary>Compares a recorded first-egg event with the exact duck genotype reference; never predicts laying.</summary>
    public sealed class DuckFirstLayBenchmarkAssessmentEngine
    {
        public DuckFirstLayBenchmarkAssessment Assess(AnimalIdentity duck,
            SimulationTime firstEggObservedAt, double measuredBodyWeightKg,
            double measuredFirstEggWeightGrams, DuckFirstLayPerformanceReference reference)
        {
            if (duck == null) throw new ArgumentNullException(nameof(duck));
            if (reference == null) throw new ArgumentNullException(nameof(reference));
            if (duck.SpeciesCode != "duck" || duck.Sex != AnimalSex.Female)
                throw new InvalidOperationException("First-lay benchmarking requires a female domestic duck.");
            if (!string.Equals(duck.BreedId, reference.BreedId, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The reference genotype must match the duck's registered breed/line ID.");
            if (!duck.BirthTimeKnown || !duck.TryGetAgeHours(firstEggObservedAt, out var ageHours) || ageHours <= 0)
                throw new ArgumentException("A known birth time and later first-egg observation are required.", nameof(firstEggObservedAt));
            if (double.IsNaN(measuredBodyWeightKg) || double.IsInfinity(measuredBodyWeightKg) || measuredBodyWeightKg <= 0)
                throw new ArgumentOutOfRangeException(nameof(measuredBodyWeightKg));
            if (double.IsNaN(measuredFirstEggWeightGrams) || double.IsInfinity(measuredFirstEggWeightGrams) || measuredFirstEggWeightGrams <= 0)
                throw new ArgumentOutOfRangeException(nameof(measuredFirstEggWeightGrams));

            double ageWeeks = ageHours / 168d;
            return new DuckFirstLayBenchmarkAssessment(duck.Id, reference.GenotypeCode,
                ageWeeks, reference, measuredBodyWeightKg * 1000d, measuredFirstEggWeightGrams);
        }
    }
}
