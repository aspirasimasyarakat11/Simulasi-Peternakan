namespace LivestockDynasty.Core
{
    /// <summary>Newly hatched individual plus its immutable identity and inherited genotype.</summary>
    public sealed class AvianHatchlingRecord
    {
        public AnimalIdentity Identity { get; }
        public GenotypeProfile Genotype { get; }
        public System.Guid EggId { get; }

        public AvianHatchlingRecord(System.Guid eggId, AnimalIdentity identity, GenotypeProfile genotype)
        {
            if (eggId == System.Guid.Empty) throw new System.ArgumentException("Egg ID is required.", nameof(eggId));
            Identity = identity ?? throw new System.ArgumentNullException(nameof(identity));
            Genotype = genotype ?? throw new System.ArgumentNullException(nameof(genotype));
            if (identity.Id != genotype.AnimalId) throw new System.ArgumentException("Hatchling genotype owner must match identity.");
            EggId = eggId;
        }
    }
}