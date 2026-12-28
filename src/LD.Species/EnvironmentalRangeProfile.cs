using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Reviewed ambient temperature and relative-humidity reference for one explicit population.
    /// These ranges are descriptive reference bands, not universal welfare or heat-stress limits.
    /// </summary>
    public sealed class EnvironmentalRangeProfile
    {
        public string SpeciesCode { get; }
        public string BreedScope { get; }
        public string AnimalClass { get; }
        public string ProductionStage { get; }
        public double MinimumTemperatureCelsius { get; }
        public double MaximumTemperatureCelsius { get; }
        public double MinimumRelativeHumidityPercent { get; }
        public double MaximumRelativeHumidityPercent { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }
        public string PopulationScope { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }
        public string ReviewStatus { get; }
        public bool IsApprovedForGameplay => string.Equals(
            ReviewStatus, "approved", StringComparison.OrdinalIgnoreCase);

        public EnvironmentalRangeProfile(string speciesCode, string breedScope,
            string animalClass, string productionStage,
            double minimumTemperatureCelsius, double maximumTemperatureCelsius,
            double minimumRelativeHumidityPercent, double maximumRelativeHumidityPercent,
            string sourceTitle, string sourceUri, string sourcePublisher,
            string populationScope, BiologicalEvidenceGrade evidenceGrade, string reviewStatus)
        {
            if (string.IsNullOrWhiteSpace(speciesCode) || !SpeciesCodeRules.IsPlayable(speciesCode))
                throw new ArgumentException("A playable species code is required.", nameof(speciesCode));
            Require(breedScope, nameof(breedScope));
            Require(animalClass, nameof(animalClass));
            Require(productionStage, nameof(productionStage));
            RequireFinite(minimumTemperatureCelsius, nameof(minimumTemperatureCelsius));
            RequireFinite(maximumTemperatureCelsius, nameof(maximumTemperatureCelsius));
            RequireFinite(minimumRelativeHumidityPercent, nameof(minimumRelativeHumidityPercent));
            RequireFinite(maximumRelativeHumidityPercent, nameof(maximumRelativeHumidityPercent));
            if (minimumTemperatureCelsius > maximumTemperatureCelsius)
                throw new ArgumentException("Minimum temperature cannot exceed maximum temperature.");
            if (minimumRelativeHumidityPercent < 0 || maximumRelativeHumidityPercent > 100 ||
                minimumRelativeHumidityPercent > maximumRelativeHumidityPercent)
                throw new ArgumentOutOfRangeException(nameof(minimumRelativeHumidityPercent),
                    "Relative humidity bounds must be ordered and within 0–100 percent.");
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
            MinimumTemperatureCelsius = minimumTemperatureCelsius;
            MaximumTemperatureCelsius = maximumTemperatureCelsius;
            MinimumRelativeHumidityPercent = minimumRelativeHumidityPercent;
            MaximumRelativeHumidityPercent = maximumRelativeHumidityPercent;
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

        private static void RequireFinite(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentOutOfRangeException(name, "Environmental readings and bounds must be finite.");
        }
    }
}
