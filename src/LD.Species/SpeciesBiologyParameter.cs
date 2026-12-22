using System;

namespace LivestockDynasty.Species
{
    /// <summary>One measurable biological parameter with explicit provenance.</summary>
    public sealed class SpeciesBiologyParameter
    {
        public string ParameterCode { get; }
        public double Value { get; }
        public string UnitCode { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string Publisher { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }
        public string PopulationOrBreedScope { get; }
        public string Notes { get; }

        public SpeciesBiologyParameter(string parameterCode, double value, string unitCode,
            string sourceTitle, string sourceUri, string publisher,
            BiologicalEvidenceGrade evidenceGrade, string populationOrBreedScope = null,
            string notes = null)
        {
            if (string.IsNullOrWhiteSpace(parameterCode)) throw new ArgumentException("Parameter code is required.", nameof(parameterCode));
            if (double.IsNaN(value) || double.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value));
            if (string.IsNullOrWhiteSpace(unitCode)) throw new ArgumentException("Unit code is required.", nameof(unitCode));
            if (string.IsNullOrWhiteSpace(sourceTitle)) throw new ArgumentException("Source title is required.", nameof(sourceTitle));
            if (!Uri.TryCreate(sourceUri, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
                throw new ArgumentException("A valid HTTP(S) source URI is required.", nameof(sourceUri));
            if (string.IsNullOrWhiteSpace(publisher)) throw new ArgumentException("Publisher is required.", nameof(publisher));
            if (!Enum.IsDefined(typeof(BiologicalEvidenceGrade), evidenceGrade)) throw new ArgumentOutOfRangeException(nameof(evidenceGrade));

            ParameterCode = parameterCode.Trim().ToLowerInvariant();
            Value = value;
            UnitCode = unitCode.Trim().ToLowerInvariant();
            SourceTitle = sourceTitle.Trim();
            SourceUri = uri.AbsoluteUri;
            Publisher = publisher.Trim();
            EvidenceGrade = evidenceGrade;
            PopulationOrBreedScope = populationOrBreedScope == null ? null : populationOrBreedScope.Trim();
            Notes = notes == null ? null : notes.Trim();
        }
    }
}