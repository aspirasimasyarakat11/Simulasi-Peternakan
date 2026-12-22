using System;
using System.Collections.Generic;
using System.Linq;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public sealed class AgeBandGrowthPoint
    {
        public long MinimumAgeDays { get; }
        public long MaximumAgeDays { get; }
        public double MeanWeightKg { get; }
        public double? StandardDeviationKg { get; }

        public AgeBandGrowthPoint(long minimumAgeDays, long maximumAgeDays,
            double meanWeightKg, double? standardDeviationKg = null)
        {
            if (minimumAgeDays < 0 || maximumAgeDays < minimumAgeDays)
                throw new ArgumentOutOfRangeException(nameof(minimumAgeDays));
            if (double.IsNaN(meanWeightKg) || double.IsInfinity(meanWeightKg) || meanWeightKg <= 0)
                throw new ArgumentOutOfRangeException(nameof(meanWeightKg));
            if (standardDeviationKg.HasValue &&
                (double.IsNaN(standardDeviationKg.Value) || double.IsInfinity(standardDeviationKg.Value) ||
                 standardDeviationKg.Value < 0))
                throw new ArgumentOutOfRangeException(nameof(standardDeviationKg));
            MinimumAgeDays = minimumAgeDays;
            MaximumAgeDays = maximumAgeDays;
            MeanWeightKg = meanWeightKg;
            StandardDeviationKg = standardDeviationKg;
        }
    }

    /// <summary>Age-band population benchmarks; no interpolation or extrapolation between unsupported ages.</summary>
    public sealed class AgeBandGrowthReference
    {
        private readonly AgeBandGrowthPoint[] _points;
        public string SpeciesCode { get; }
        public string BreedId { get; }
        public string SexScope { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }
        public string PopulationScope { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }
        public IReadOnlyList<AgeBandGrowthPoint> Points => Array.AsReadOnly(_points);

        public AgeBandGrowthReference(string speciesCode, string breedId, string sexScope,
            IEnumerable<AgeBandGrowthPoint> points, string sourceTitle, string sourceUri,
            string sourcePublisher, string populationScope, BiologicalEvidenceGrade evidenceGrade)
        {
            if (!SpeciesCodeRules.IsPlayable(speciesCode)) throw new ArgumentException("Playable species code is required.", nameof(speciesCode));
            if (string.IsNullOrWhiteSpace(breedId) || string.IsNullOrWhiteSpace(sexScope))
                throw new ArgumentException("Breed ID and sex scope are required.");
            if (points == null) throw new ArgumentNullException(nameof(points));
            if (string.IsNullOrWhiteSpace(sourceTitle) || string.IsNullOrWhiteSpace(sourcePublisher) ||
                string.IsNullOrWhiteSpace(populationScope))
                throw new ArgumentException("Growth reference provenance and population scope are required.");
            if (!Uri.TryCreate(sourceUri, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("A valid HTTP(S) source URI is required.", nameof(sourceUri));
            if (!Enum.IsDefined(typeof(BiologicalEvidenceGrade), evidenceGrade))
                throw new ArgumentOutOfRangeException(nameof(evidenceGrade));

            _points = points.OrderBy(x => x.MinimumAgeDays).ToArray();
            if (_points.Length == 0 || _points.Any(x => x == null))
                throw new ArgumentException("At least one growth benchmark point is required.", nameof(points));
            for (int i = 1; i < _points.Length; i++)
                if (_points[i].MinimumAgeDays <= _points[i - 1].MaximumAgeDays)
                    throw new ArgumentException("Growth age bands cannot overlap.", nameof(points));

            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            BreedId = breedId.Trim().ToLowerInvariant();
            SexScope = sexScope.Trim();
            SourceTitle = sourceTitle.Trim();
            SourceUri = uri.AbsoluteUri;
            SourcePublisher = sourcePublisher.Trim();
            PopulationScope = populationScope.Trim();
            EvidenceGrade = evidenceGrade;
        }

        public AgeBandGrowthPoint FindBenchmark(long ageDays)
        {
            if (ageDays < 0) throw new ArgumentOutOfRangeException(nameof(ageDays));
            return _points.FirstOrDefault(x =>
                ageDays >= x.MinimumAgeDays && ageDays <= x.MaximumAgeDays);
        }
    }

    public static class KacangGoatGrowthReferenceFactory
    {
        private const string SourceTitle = "Kambing Kacang, Salah Satu Sumber Daya Genetik";
        private const string SourceUri = "https://repository.pertanian.go.id/bitstream/handle/123456789/11912/kambing%20Kacang2013.pdf";

        public static AgeBandGrowthReference Create(AnimalSex sex)
        {
            if (sex != AnimalSex.Male && sex != AnimalSex.Female)
                throw new ArgumentOutOfRangeException(nameof(sex));
            bool male = sex == AnimalSex.Male;
            var points = new[]
            {
                new AgeBandGrowthPoint(0, 0, male ? 1.81 : 1.74, male ? 0.23 : 0.21),
                new AgeBandGrowthPoint(89, 91, male ? 6.69 : 6.41, male ? 1.38 : 1.34)
            };
            return new AgeBandGrowthReference("goat", "kacang",
                male ? "Male kids" : "Female kids", points, SourceTitle, SourceUri,
                "Proceedings on Indonesian Animal Genetic Resources", "Kacang goats at Sungei Putih research station; birth and 3-month weaning means.",
                BiologicalEvidenceGrade.PeerReviewed);
        }
    }

    public static class PeranakanEtawahGrowthReferenceFactory
    {
        public static AgeBandGrowthReference CreateFemale()
        {
            return new AgeBandGrowthReference("goat", "peranakan-etawah", "Female",
                new[]
                {
                    new AgeBandGrowthPoint(183, 365, 22, 5),
                    new AgeBandGrowthPoint(366, 730, 34, 6),
                    new AgeBandGrowthPoint(731, 1460, 41, 7)
                },
                "SNI 7352:2008 — Peranakan Etawah Goat Quantitative Characteristics",
                "https://repository.pertanian.go.id/server/api/core/bitstreams/c86b5624-f8e8-4f02-b0fc-0f7c685d0bb7/content",
                "Indonesian National Standard / Ministry of Agriculture repository",
                "Female Peranakan Etawah goats; age bands 0.5–1, >1–2, >2–4 years.",
                BiologicalEvidenceGrade.GovernmentOrUniversity);
        }
    }

    public static class GarutSheepGrowthReferenceFactory
    {
        public static AgeBandGrowthReference Create()
        {
            return new AgeBandGrowthReference("sheep", "garut", "Population; sex not separately specified",
                new[]
                {
                    new AgeBandGrowthPoint(180, 180, 17.21),
                    new AgeBandGrowthPoint(270, 270, 24.41),
                    new AgeBandGrowthPoint(360, 366, 29.20)
                },
                "Pertumbuhan Domba Lokal dan Komposit di Indonesia",
                "https://repository.pertanian.go.id/server/api/core/bitstreams/06e9a632-fee6-4dd7-ab7f-b81cf73e1751/content",
                "Jurnal Ilmu Ternak dan Veteriner",
                "Garut sheep; reported mean live weight at 6, 9, and 12 months in the cited study. Not a universal breed curve.",
                BiologicalEvidenceGrade.PeerReviewed);
        }
    }
}