using System;
using System.Collections.Generic;

namespace LivestockDynasty.Species
{
    /// <summary>Holds independently versioned data profiles for the seven supported species.</summary>
    public sealed class SpeciesBiologyProfileRegistry
    {
        private readonly Dictionary<string, SpeciesBiologyProfile> _profiles =
            new Dictionary<string, SpeciesBiologyProfile>(StringComparer.OrdinalIgnoreCase);

        public void Register(SpeciesBiologyProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (_profiles.ContainsKey(profile.SpeciesCode))
                throw new InvalidOperationException("A profile for this species is already registered.");
            _profiles.Add(profile.SpeciesCode, profile);
        }

        public bool TryGet(string speciesCode, out SpeciesBiologyProfile profile)
        {
            if (string.IsNullOrWhiteSpace(speciesCode)) { profile = null; return false; }
            return _profiles.TryGetValue(speciesCode.Trim(), out profile);
        }

        public IReadOnlyCollection<string> RegisteredSpeciesCodes => _profiles.Keys;
    }
}