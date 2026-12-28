using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Reviewed daily drinking-water target for one explicit animal population and stage.
    /// Values are not inferred from feed intake, temperature, or another species.
    /// </summary>
    public sealed class WaterRequirementProfile
    {
        public string SpeciesCode { get; }
        public string BreedScope { get; }
        public string AnimalClass { get; }
        public string ProductionStage { get; }
        public double LitresPerHeadPerDay { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }
        public string PopulationScope { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }
        public string ReviewStatus { get; }
        public bool IsApprovedForGameplay => string.Equals(
            ReviewStatus, "approved", StringComparison.OrdinalIgnoreCase);

        public WaterRequirementProfile(string speciesCode, string breedScope,
            string animalClass, string productionStage, double litresPerHeadPerDay,
            string sourceTitle, string sourceUri, string sourcePublisher,
            string populationScope, BiologicalEvidenceGrade evidenceGrade, string reviewStatus)
        {
            if (string.IsNullOrWhiteSpace(speciesCode) || !SpeciesCodeRules.IsPlayable(speciesCode))
                throw new ArgumentException("A playable species code is required.", nameof(speciesCode));
            Require(breedScope, nameof(breedScope));
            Require(animalClass, nameof(animalClass));
            Require(productionStage, nameof(productionStage));
            RequireFinitePositive(litresPerHeadPerDay, nameof(litresPerHeadPerDay));
            Require(sourceTitle, nameof(sourceTitle));
            Require(sourcePublisher, nameof(sourcePublisher));
            Require(populationScope, nameof(populationScope));
            Require(reviewStatus, nameof(reviewStatus));
            if (!Uri.TryCreate(sourceUri, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("A valid HTTP(S) source URI is required.", nameof(sourceUri));
            if (!Enum.IsDefined(typeof(BiologicalEvidenceGrade), evidenceGrade))
                throw new ArgumentOutOfRangeException(nameof(evidenceGrade));

            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            BreedScope = breedScope.Trim();
            AnimalClass = animalClass.Trim();
            ProductionStage = productionStage.Trim();
            LitresPerHeadPerDay = litresPerHeadPerDay;
            SourceTitle = sourceTitle.Trim();
            SourceUri = uri.AbsoluteUri;
            SourcePublisher = sourcePublisher.Trim();
            PopulationScope = populationScope.Trim();
            EvidenceGrade = evidenceGrade;
            ReviewStatus = reviewStatus.Trim().ToLowerInvariant();
        }

        private static void Require(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Evidence scope and provenance fields are required.", name);
        }

        private static void RequireFinitePositive(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0)
                throw new ArgumentOutOfRangeException(name, "Water requirement must be finite and greater than zero.");
        }
    }
}