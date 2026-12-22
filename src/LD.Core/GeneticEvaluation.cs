using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace LivestockDynasty.Core
{
    /// <summary>Estimated genetic merit values; not measured phenotype or current condition.</summary>
    public sealed class GeneticEvaluation
    {
        private readonly ReadOnlyDictionary<string, double> _traitValues;
        public AnimalId AnimalId { get; }
        public string SpeciesCode { get; }
        public IReadOnlyDictionary<string, double> TraitValues => _traitValues;

        public GeneticEvaluation(AnimalId animalId, string speciesCode, IDictionary<string, double> traitValues)
        {
            if (string.IsNullOrWhiteSpace(speciesCode)) throw new ArgumentException("Species code is required.", nameof(speciesCode));
            if (traitValues == null || traitValues.Count == 0) throw new ArgumentException("Trait values are required.", nameof(traitValues));
            var copy = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var pair in traitValues)
            {
                if (string.IsNullOrWhiteSpace(pair.Key) || double.IsNaN(pair.Value) || double.IsInfinity(pair.Value))
                    throw new ArgumentException("Trait values must have valid IDs and finite numbers.", nameof(traitValues));
                copy.Add(pair.Key, pair.Value);
            }
            AnimalId = animalId;
            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            _traitValues = new ReadOnlyDictionary<string, double>(copy);
        }
    }
}
