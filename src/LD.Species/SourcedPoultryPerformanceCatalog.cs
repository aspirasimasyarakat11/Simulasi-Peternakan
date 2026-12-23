using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Index of poultry-specific daily performance references. The references retain
    /// source-specific feed, weight-range and FCR metrics rather than flattening them
    /// into generic age-band weight points.
    /// </summary>
    public sealed class SourcedPoultryPerformanceCatalog
    {
        private readonly List<PoultryPerformanceReference> _references =
            new List<PoultryPerformanceReference>();

        public IReadOnlyList<PoultryPerformanceReference> References =>
            _references.AsReadOnly();

        public void Add(PoultryPerformanceReference reference)
        {
            if (reference == null) throw new ArgumentNullException(nameof(reference));
            if (_references.Any(existing =>
                string.Equals(existing.SpeciesCode, reference.SpeciesCode, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(existing.BreedId, reference.BreedId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(existing.SexScope, reference.SexScope, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("A poultry performance reference with the same species, line and sex scope already exists.");
            _references.Add(reference);
        }

        public PoultryPerformanceReference Find(string speciesCode, string breedId)
        {
            if (string.IsNullOrWhiteSpace(speciesCode))
                throw new ArgumentException("Species code is required.", nameof(speciesCode));
            if (string.IsNullOrWhiteSpace(breedId))
                throw new ArgumentException("Breed ID is required.", nameof(breedId));
            return _references.FirstOrDefault(reference =>
                string.Equals(reference.SpeciesCode, speciesCode.Trim(), StringComparison.OrdinalIgnoreCase) &&
                string.Equals(reference.BreedId, breedId.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public static SourcedPoultryPerformanceCatalog CreateSourcedStarterCatalog()
        {
            var catalog = new SourcedPoultryPerformanceCatalog();
            catalog.Add(Ross308BroilerPerformanceFactory.CreateAsHatched());
            catalog.Add(PekinDuckGrowthReferenceFactory.Create());
            return catalog;
        }
    }
}
