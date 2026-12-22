using System;
using System.Collections.Generic;

namespace LivestockDynasty.Core
{
    /// <summary>Species-catalog rule mapping alleles at one locus to a quantitative trait effect.</summary>
    public sealed class GeneticLocusRule
    {
        private readonly Dictionary<string, double> _alleleEffects;
        private readonly Dictionary<string, double> _dominanceEffects;

        public string SpeciesCode { get; }
        public string LocusId { get; }
        public string TraitId { get; }

        public GeneticLocusRule(string speciesCode, string locusId, string traitId,
            IDictionary<string, double> alleleEffects, IDictionary<string, double> dominanceEffects = null)
        {
            if (string.IsNullOrWhiteSpace(speciesCode)) throw new ArgumentException("Species code is required.", nameof(speciesCode));
            if (string.IsNullOrWhiteSpace(locusId)) throw new ArgumentException("Locus ID is required.", nameof(locusId));
            if (string.IsNullOrWhiteSpace(traitId)) throw new ArgumentException("Trait ID is required.", nameof(traitId));
            if (alleleEffects == null || alleleEffects.Count == 0) throw new ArgumentException("Allele effects are required.", nameof(alleleEffects));

            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            LocusId = locusId.Trim();
            TraitId = traitId.Trim();
            _alleleEffects = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var pair in alleleEffects)
            {
                if (string.IsNullOrWhiteSpace(pair.Key) || double.IsNaN(pair.Value) || double.IsInfinity(pair.Value))
                    throw new ArgumentException("Allele effects must have valid names and finite values.", nameof(alleleEffects));
                _alleleEffects.Add(pair.Key, pair.Value);
            }

            _dominanceEffects = new Dictionary<string, double>(StringComparer.Ordinal);
            if (dominanceEffects != null)
            {
                foreach (var pair in dominanceEffects)
                {
                    if (string.IsNullOrWhiteSpace(pair.Key) || double.IsNaN(pair.Value) || double.IsInfinity(pair.Value))
                        throw new ArgumentException("Dominance effects must have valid keys and finite values.", nameof(dominanceEffects));
                    _dominanceEffects.Add(pair.Key, pair.Value);
                }
            }
        }

        public double Evaluate(LocusGenotype genotype)
        {
            if (genotype == null) throw new ArgumentNullException(nameof(genotype));
            if (!string.Equals(genotype.LocusId, LocusId, StringComparison.Ordinal))
                throw new ArgumentException("Genotype locus does not match this rule.", nameof(genotype));
            if (!_alleleEffects.TryGetValue(genotype.MaternalAllele, out double maternalEffect) ||
                !_alleleEffects.TryGetValue(genotype.PaternalAllele, out double paternalEffect))
                throw new InvalidOperationException("Allele is missing from the species trait catalog for locus " + LocusId + ".");

            double result = maternalEffect + paternalEffect;
            if (!genotype.IsHomozygous)
            {
                string key = MakePairKey(genotype.MaternalAllele, genotype.PaternalAllele);
                if (_dominanceEffects.TryGetValue(key, out double dominance)) result += dominance;
            }
            return result;
        }

        private static string MakePairKey(string first, string second)
        {
            return string.CompareOrdinal(first, second) <= 0 ? first + "|" + second : second + "|" + first;
        }
    }
}
