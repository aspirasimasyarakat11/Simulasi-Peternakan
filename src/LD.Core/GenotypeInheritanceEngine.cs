using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Diploid Mendelian inheritance: offspring receives one randomly selected allele
    /// from each parent at every shared autosomal locus. Species/locus schemas must match.
    /// </summary>
    public sealed class GenotypeInheritanceEngine
    {
        public GenotypeProfile CreateOffspring(AnimalIdentity dam, GenotypeProfile damGenotype,
            AnimalIdentity sire, GenotypeProfile sireGenotype, AnimalId offspringId,
            IAlleleRandomSource random)
        {
            if (dam == null) throw new ArgumentNullException(nameof(dam));
            if (sire == null) throw new ArgumentNullException(nameof(sire));
            if (damGenotype == null) throw new ArgumentNullException(nameof(damGenotype));
            if (sireGenotype == null) throw new ArgumentNullException(nameof(sireGenotype));
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (dam.Sex != AnimalSex.Female) throw new ArgumentException("Dam must be female.", nameof(dam));
            if (sire.Sex != AnimalSex.Male) throw new ArgumentException("Sire must be male.", nameof(sire));
            if (dam.Id != damGenotype.AnimalId || sire.Id != sireGenotype.AnimalId)
                throw new ArgumentException("Genotype owner does not match parent identity.");
            if (!string.Equals(dam.SpeciesCode, sire.SpeciesCode, StringComparison.Ordinal) ||
                !string.Equals(dam.SpeciesCode, damGenotype.SpeciesCode, StringComparison.Ordinal) ||
                !string.Equals(dam.SpeciesCode, sireGenotype.SpeciesCode, StringComparison.Ordinal))
                throw new InvalidOperationException("Cross-species inheritance is not supported.");

            var damLoci = damGenotype.Loci.Keys.OrderBy(x => x, StringComparer.Ordinal).ToArray();
            var sireLoci = sireGenotype.Loci.Keys.OrderBy(x => x, StringComparer.Ordinal).ToArray();
            if (!damLoci.SequenceEqual(sireLoci, StringComparer.Ordinal))
                throw new InvalidOperationException("Parent genotypes must use the same locus schema.");

            var offspringLoci = new List<LocusGenotype>(damLoci.Length);
            foreach (string locusId in damLoci)
            {
                var maternal = damGenotype.GetLocus(locusId);
                var paternal = sireGenotype.GetLocus(locusId);
                int maternalIndex = random.NextAlleleIndex();
                int paternalIndex = random.NextAlleleIndex();
                if (maternalIndex < 0 || maternalIndex > 1 || paternalIndex < 0 || paternalIndex > 1)
                    throw new InvalidOperationException("Random source must return only 0 or 1.");

                string maternalAllele = maternalIndex == 0 ? maternal.MaternalAllele : maternal.PaternalAllele;
                string paternalAllele = paternalIndex == 0 ? paternal.MaternalAllele : paternal.PaternalAllele;
                offspringLoci.Add(new LocusGenotype(locusId, maternalAllele, paternalAllele));
            }

            return new GenotypeProfile(offspringId, dam.SpeciesCode, offspringLoci);
        }
    }
}
