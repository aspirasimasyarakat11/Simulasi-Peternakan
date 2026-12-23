using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Evidence map entry describing which published nutrition measures exist for a
    /// population/stage. It is not a numeric requirement and cannot be used as a ration target.
    /// </summary>
    public sealed class SpeciesNutritionEvidenceRecord
    {
        private readonly ReadOnlyCollection<string> _availableMetrics;
        private readonly ReadOnlyCollection<string> _limitations;

        public string SpeciesCode { get; }
        public string AnimalClass { get; }
        public string ProductionStageScope { get; }
        public string PopulationScope { get; }
        public string NutrientBasis { get; }
        public IReadOnlyList<string> AvailableMetrics => _availableMetrics;
        public IReadOnlyList<string> Limitations => _limitations;
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }
        public string ReviewStatus { get; }
        public bool IsApprovedForGameplay => string.Equals(ReviewStatus, "approved", StringComparison.OrdinalIgnoreCase);

        public SpeciesNutritionEvidenceRecord(string speciesCode, string animalClass,
            string productionStageScope, string populationScope, string nutrientBasis,
            IEnumerable<string> availableMetrics, IEnumerable<string> limitations,
            string sourceTitle, string sourceUri, string sourcePublisher,
            BiologicalEvidenceGrade evidenceGrade, string reviewStatus)
        {
            if (string.IsNullOrWhiteSpace(speciesCode) || !SpeciesCodeRules.IsPlayable(speciesCode))
                throw new ArgumentException("A playable species code is required.", nameof(speciesCode));
            Require(animalClass, nameof(animalClass));
            Require(productionStageScope, nameof(productionStageScope));
            Require(populationScope, nameof(populationScope));
            Require(nutrientBasis, nameof(nutrientBasis));
            Require(sourceTitle, nameof(sourceTitle));
            Require(sourcePublisher, nameof(sourcePublisher));
            Require(reviewStatus, nameof(reviewStatus));
            if (availableMetrics == null) throw new ArgumentNullException(nameof(availableMetrics));
            if (limitations == null) throw new ArgumentNullException(nameof(limitations));
            if (!Uri.TryCreate(sourceUri, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("A valid HTTP(S) source URI is required.", nameof(sourceUri));
            if (!Enum.IsDefined(typeof(BiologicalEvidenceGrade), evidenceGrade))
                throw new ArgumentOutOfRangeException(nameof(evidenceGrade));

            var metrics = availableMetrics.Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var caveats = limitations.Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (metrics.Length == 0) throw new ArgumentException("At least one reported metric is required.", nameof(availableMetrics));
            if (caveats.Length == 0) throw new ArgumentException("Evidence limitations must be explicit.", nameof(limitations));

            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            AnimalClass = animalClass.Trim();
            ProductionStageScope = productionStageScope.Trim();
            PopulationScope = populationScope.Trim();
            NutrientBasis = nutrientBasis.Trim();
            _availableMetrics = Array.AsReadOnly(metrics);
            _limitations = Array.AsReadOnly(caveats);
            SourceTitle = sourceTitle.Trim();
            SourceUri = uri.AbsoluteUri;
            SourcePublisher = sourcePublisher.Trim();
            EvidenceGrade = evidenceGrade;
            ReviewStatus = reviewStatus.Trim().ToLowerInvariant();
        }

        private static void Require(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Evidence scope and provenance fields are required.", name);
        }
    }
}