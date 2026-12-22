using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Immutable genotype for one species. This records inherited alleles, not visible traits
    /// or current body condition.
    /// </summary>
    public sealed class GenotypeProfile
    {
        private readonly ReadOnlyDictionary<string, LocusGenotype> _loci;

        public AnimalId AnimalId { get; }
        public string SpeciesCode { get; }
        public IReadOnlyDictionary<string, LocusGenotype> Loci => _loci;

        public GenotypeProfile(AnimalId animalId, string speciesCode, IEnumerable<LocusGenotype> loci)
        {
            if (string.IsNullOrWhiteSpace(speciesCode)) throw new ArgumentException("Species code is required.", nameof(speciesCode));
            if (loci == null) throw new ArgumentNullException(nameof(loci));

            var map = new Dictionary<string, LocusGenotype>(StringComparer.Ordinal);
            foreach (var locus in loci)
            {
                if (locus == null) throw new ArgumentException("Genotype cannot contain a null locus.", nameof(loci));
                if (!map.TryAdd(locus.LocusId, locus))
                    throw new ArgumentException("Duplicate locus ID: " + locus.LocusId, nameof(loci));
            }
            if (map.Count == 0) throw new ArgumentException("At least one locus is required.", nameof(loci));

            AnimalId = animalId;
            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            _loci = new ReadOnlyDictionary<string, LocusGenotype>(map);
        }

        public LocusGenotype GetLocus(string locusId)
        {
            if (string.IsNullOrWhiteSpace(locusId)) throw new ArgumentException("Locus ID is required.", nameof(locusId));
            if (!_loci.TryGetValue(locusId, out var locus))
                throw new KeyNotFoundException("Genotype does not contain locus: " + locusId);
            return locus;
        }
    }
}
