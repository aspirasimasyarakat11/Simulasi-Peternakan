using System;

namespace LivestockDynasty.Core
{
    /// <summary>Two inherited alleles at one diploid genetic locus.</summary>
    public sealed class LocusGenotype
    {
        public string LocusId { get; }
        public string MaternalAllele { get; }
        public string PaternalAllele { get; }

        public LocusGenotype(string locusId, string maternalAllele, string paternalAllele)
        {
            if (string.IsNullOrWhiteSpace(locusId)) throw new ArgumentException("Locus ID is required.", nameof(locusId));
            if (string.IsNullOrWhiteSpace(maternalAllele)) throw new ArgumentException("Maternal allele is required.", nameof(maternalAllele));
            if (string.IsNullOrWhiteSpace(paternalAllele)) throw new ArgumentException("Paternal allele is required.", nameof(paternalAllele));
            LocusId = locusId.Trim();
            MaternalAllele = maternalAllele.Trim();
            PaternalAllele = paternalAllele.Trim();
        }

        public bool IsHomozygous => string.Equals(MaternalAllele, PaternalAllele, StringComparison.Ordinal);
    }
}
