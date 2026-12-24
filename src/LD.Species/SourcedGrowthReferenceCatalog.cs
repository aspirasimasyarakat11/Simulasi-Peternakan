using System;
using System.Collections.Generic;
using System.Linq;
using System.Collections.ObjectModel;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// In-memory index of sourced growth references. Entries remain research/reference data;
    /// adding a reference does not approve it as an individual gameplay target.
    /// </summary>
    public sealed class SourcedGrowthReferenceCatalog
    {
        private readonly List<AgeBandGrowthReference> _ageBandReferences =
            new List<AgeBandGrowthReference>();
        private readonly List<SourcedGompertzGrowthReference> _gompertzReferences =
            new List<SourcedGompertzGrowthReference>();
        private readonly List<BaliCattleGrowthReference> _baliCattleReferences =
            new List<BaliCattleGrowthReference>();

        public IReadOnlyList<AgeBandGrowthReference> AgeBandReferences =>
            new ReadOnlyCollection<AgeBandGrowthReference>(_ageBandReferences);
        public IReadOnlyList<SourcedGompertzGrowthReference> GompertzReferences =>
            new ReadOnlyCollection<SourcedGompertzGrowthReference>(_gompertzReferences);
        public IReadOnlyList<BaliCattleGrowthReference> BaliCattleReferences =>
            new ReadOnlyCollection<BaliCattleGrowthReference>(_baliCattleReferences);

        public void Add(AgeBandGrowthReference reference)
        {
            if (reference == null) throw new ArgumentNullException(nameof(reference));
            if (_ageBandReferences.Any(existing =>
                string.Equals(existing.SpeciesCode, reference.SpeciesCode, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(existing.BreedId, reference.BreedId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(existing.SexScope, reference.SexScope, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("A growth reference with the same species, breed, and sex scope already exists.");
            _ageBandReferences.Add(reference);
        }

        public void Add(SourcedGompertzGrowthReference reference)
        {
            if (reference == null) throw new ArgumentNullException(nameof(reference));
            if (_gompertzReferences.Any(existing =>
                string.Equals(existing.SpeciesCode, reference.SpeciesCode, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(existing.BreedId, reference.BreedId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(existing.SexScope, reference.SexScope, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("A Gompertz growth reference with the same species, breed, and sex scope already exists.");
            _gompertzReferences.Add(reference);
        }

        public SourcedGompertzGrowthReference FindGompertzReference(string speciesCode, string breedId)
        {
            if (string.IsNullOrWhiteSpace(speciesCode)) throw new ArgumentException("Species code is required.", nameof(speciesCode));
            if (string.IsNullOrWhiteSpace(breedId)) throw new ArgumentException("Breed ID is required.", nameof(breedId));
            return _gompertzReferences.FirstOrDefault(reference =>
                string.Equals(reference.SpeciesCode, speciesCode.Trim(), StringComparison.OrdinalIgnoreCase) &&
                string.Equals(reference.BreedId, breedId.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public void Add(BaliCattleGrowthReference reference)
        {
            if (reference == null) throw new ArgumentNullException(nameof(reference));
            if (_baliCattleReferences.Any(existing =>
                string.Equals(existing.RegionCode, reference.RegionCode, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("A Bali cattle reference for this region already exists.");
            _baliCattleReferences.Add(reference);
        }

        public IReadOnlyList<AgeBandGrowthReference> FindAgeBandReferences(string speciesCode, string breedId)
        {
            if (string.IsNullOrWhiteSpace(speciesCode)) throw new ArgumentException("Species code is required.", nameof(speciesCode));
            if (string.IsNullOrWhiteSpace(breedId)) throw new ArgumentException("Breed ID is required.", nameof(breedId));
            return _ageBandReferences.Where(reference =>
                string.Equals(reference.SpeciesCode, speciesCode.Trim(), StringComparison.OrdinalIgnoreCase) &&
                string.Equals(reference.BreedId, breedId.Trim(), StringComparison.OrdinalIgnoreCase)).ToList().AsReadOnly();
        }

        public BaliCattleGrowthReference FindBaliCattleReference(string regionCode)
        {
            if (string.IsNullOrWhiteSpace(regionCode)) throw new ArgumentException("Region code is required.", nameof(regionCode));
            return _baliCattleReferences.FirstOrDefault(reference =>
                string.Equals(reference.RegionCode, regionCode.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public static SourcedGrowthReferenceCatalog CreateSourcedStarterCatalog()
        {
            var catalog = new SourcedGrowthReferenceCatalog();
            catalog.Add(KacangGoatGrowthReferenceFactory.Create(AnimalSex.Male));
            catalog.Add(KacangGoatGrowthReferenceFactory.Create(AnimalSex.Female));
            catalog.Add(PeranakanEtawahGrowthReferenceFactory.CreateFemale());
            catalog.Add(GarutSheepGrowthReferenceFactory.Create());
            catalog.Add(LocalWhiteMuscovyGrowthReferenceFactory.Create());
            catalog.Add(KubChickenGrowthReferenceFactory.Create(AnimalSex.Male));
            catalog.Add(KubChickenGrowthReferenceFactory.Create(AnimalSex.Female));
            catalog.Add(NorthInsanaLocalPigGrowthReferenceFactory.Create());
            catalog.Add(ThoroughbredGrowthReferenceFactory.Create(AnimalSex.Male));
            catalog.Add(ThoroughbredGrowthReferenceFactory.Create(AnimalSex.Female));
            catalog.Add(BaliCattleGrowthProfileFactory.CreateRegionalReference("Bali"));
            catalog.Add(BaliCattleGrowthProfileFactory.CreateRegionalReference("NTT"));
            catalog.Add(BaliCattleGrowthProfileFactory.CreateRegionalReference("Sulawesi Selatan"));
            return catalog;
        }
    }
}
