using System;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// A source-scoped dietary nutrient-density reference. Values describe diet composition,
    /// not daily animal intake, and are research-only until separately reviewed and approved.
    /// Energy and phosphorus bases are explicit because source tables are not interchangeable.
    /// </summary>
    public sealed class DietaryNutrientDensityReference
    {
        public string SpeciesCode { get; }
        public string AnimalClass { get; }
        public string ProductionStage { get; }
        public string PopulationScope { get; }
        public string EnergySystem { get; }
        public double? EnergyKcalPerKg { get; }
        public double? CrudeProteinPercent { get; }
        public double? LysinePercent { get; }
        public string LysineBasis { get; }
        public double? CalciumPercent { get; }
        public double? PhosphorusPercent { get; }
        public string PhosphorusBasis { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }
        public string ReviewStatus { get; }
        public bool IsApprovedForGameplay => string.Equals(ReviewStatus, "approved", StringComparison.OrdinalIgnoreCase);

        public DietaryNutrientDensityReference(string speciesCode, string animalClass,
            string productionStage, string populationScope, string energySystem,
            double? energyKcalPerKg, double? crudeProteinPercent, double? lysinePercent,
            string lysineBasis, double? calciumPercent, double? phosphorusPercent, string phosphorusBasis,
            string sourceTitle, string sourceUri, string sourcePublisher,
            BiologicalEvidenceGrade evidenceGrade, string reviewStatus)
        {
            Require(speciesCode, nameof(speciesCode));
            if (!SpeciesCodeRules.IsPlayable(speciesCode))
                throw new ArgumentException("A playable species code is required.", nameof(speciesCode));
            Require(animalClass, nameof(animalClass));
            Require(productionStage, nameof(productionStage));
            Require(populationScope, nameof(populationScope));
            Require(energySystem, nameof(energySystem));
            Require(sourceTitle, nameof(sourceTitle));
            Require(sourcePublisher, nameof(sourcePublisher));
            Require(reviewStatus, nameof(reviewStatus));
            if (energyKcalPerKg.HasValue) ValidateNonNegative(energyKcalPerKg.Value, nameof(energyKcalPerKg));
            if (crudeProteinPercent.HasValue) ValidatePercent(crudeProteinPercent.Value, nameof(crudeProteinPercent));
            if (lysinePercent.HasValue) ValidatePercent(lysinePercent.Value, nameof(lysinePercent));
            if (lysinePercent.HasValue) Require(lysineBasis, nameof(lysineBasis));
            if (calciumPercent.HasValue) ValidatePercent(calciumPercent.Value, nameof(calciumPercent));
            if (phosphorusPercent.HasValue) ValidatePercent(phosphorusPercent.Value, nameof(phosphorusPercent));
            if (phosphorusPercent.HasValue) Require(phosphorusBasis, nameof(phosphorusBasis));
            if (!Uri.TryCreate(sourceUri, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("A valid HTTP(S) source URI is required.", nameof(sourceUri));
            if (!Enum.IsDefined(typeof(BiologicalEvidenceGrade), evidenceGrade))
                throw new ArgumentOutOfRangeException(nameof(evidenceGrade));

            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            AnimalClass = animalClass.Trim();
            ProductionStage = productionStage.Trim();
            PopulationScope = populationScope.Trim();
            EnergySystem = energySystem.Trim();
            EnergyKcalPerKg = energyKcalPerKg;
            CrudeProteinPercent = crudeProteinPercent;
            LysinePercent = lysinePercent;
            LysineBasis = lysineBasis == null ? null : lysineBasis.Trim();
            CalciumPercent = calciumPercent;
            PhosphorusPercent = phosphorusPercent;
            PhosphorusBasis = phosphorusBasis == null ? null : phosphorusBasis.Trim();
            SourceTitle = sourceTitle.Trim();
            SourceUri = uri.AbsoluteUri;
            SourcePublisher = sourcePublisher.Trim();
            EvidenceGrade = evidenceGrade;
            ReviewStatus = reviewStatus.Trim().ToLowerInvariant();
        }

        private static void Require(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Diet reference scope and provenance are required.", name);
        }

        private static void ValidateNonNegative(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
                throw new ArgumentOutOfRangeException(name);
        }

        private static void ValidatePercent(double value, string name)
        {
            ValidateNonNegative(value, name);
            if (value > 100) throw new ArgumentOutOfRangeException(name);
        }
    }
}
