using System;
using System.Collections.Generic;

namespace LivestockDynasty.Species
{
    /// <summary>Versioned biological data for exactly one species. Empty profiles are allowed during research.</summary>
    public sealed class SpeciesBiologyProfile
    {
        private readonly Dictionary<string, SpeciesBiologyParameter> _parameters =
            new Dictionary<string, SpeciesBiologyParameter>(StringComparer.OrdinalIgnoreCase);

        public string SpeciesCode { get; }
        public int ProfileVersion { get; }
        public string ReviewStatus { get; }
        public IReadOnlyCollection<string> ParameterCodes => _parameters.Keys;

        public SpeciesBiologyProfile(string speciesCode, int profileVersion, string reviewStatus)
        {
            if (string.IsNullOrWhiteSpace(speciesCode)) throw new ArgumentException("Species code is required.", nameof(speciesCode));
            if (!SpeciesCodeRules.IsPlayable(speciesCode)) throw new ArgumentException("Species is outside the seven-species scope.", nameof(speciesCode));
            if (profileVersion < 1) throw new ArgumentOutOfRangeException(nameof(profileVersion));
            if (string.IsNullOrWhiteSpace(reviewStatus)) throw new ArgumentException("Review status is required.", nameof(reviewStatus));
            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            ProfileVersion = profileVersion;
            ReviewStatus = reviewStatus.Trim().ToLowerInvariant();
        }

        public void AddParameter(SpeciesBiologyParameter parameter)
        {
            if (parameter == null) throw new ArgumentNullException(nameof(parameter));
            if (_parameters.ContainsKey(parameter.ParameterCode))
                throw new InvalidOperationException("Parameter code already exists in this species profile.");
            _parameters.Add(parameter.ParameterCode, parameter);
        }

        public bool TryGetParameter(string parameterCode, out SpeciesBiologyParameter parameter)
        {
            if (string.IsNullOrWhiteSpace(parameterCode)) { parameter = null; return false; }
            return _parameters.TryGetValue(parameterCode.Trim(), out parameter);
        }
    }

    internal static class SpeciesCodeRules
    {
        public static bool IsPlayable(string code)
        {
            switch (code.Trim().ToLowerInvariant())
            {
                case "cattle": case "chicken": case "goat": case "sheep":
                case "pig": case "duck": case "horse": return true;
                default: return false;
            }
        }
    }
}