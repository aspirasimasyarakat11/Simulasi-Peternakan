using System;

namespace LivestockDynasty.Core
{
    /// <summary>Immutable record of a mating exposure linking one dam and one sire.</summary>
    public sealed class AvianMatingRecord
    {
        public Guid MatingId { get; }
        public AnimalId DamId { get; }
        public AnimalId SireId { get; }
        public string SpeciesCode { get; }
        public SimulationTime MatedAt { get; }

        public AvianMatingRecord(AnimalIdentity dam, AnimalLifecycleStatus damStatus,
            AnimalIdentity sire, AnimalLifecycleStatus sireStatus, SimulationTime matedAt)
        {
            if (dam == null) throw new ArgumentNullException(nameof(dam));
            if (sire == null) throw new ArgumentNullException(nameof(sire));
            if (dam.SpeciesCode != sire.SpeciesCode ||
                (dam.SpeciesCode != "chicken" && dam.SpeciesCode != "duck"))
                throw new InvalidOperationException("Mating pair must be the same avian species.");
            if (dam.Sex != AnimalSex.Female || sire.Sex != AnimalSex.Male)
                throw new InvalidOperationException("Avian mating requires a female dam and male sire.");
            if (damStatus != AnimalLifecycleStatus.Alive || sireStatus != AnimalLifecycleStatus.Alive)
                throw new InvalidOperationException("Both birds must be alive at mating.");
            if (dam.Id == sire.Id) throw new InvalidOperationException("An animal cannot mate with itself.");
            if (matedAt < dam.BirthTime || matedAt < sire.BirthTime)
                throw new ArgumentOutOfRangeException(nameof(matedAt));

            MatingId = Guid.NewGuid();
            DamId = dam.Id;
            SireId = sire.Id;
            SpeciesCode = dam.SpeciesCode;
            MatedAt = matedAt;
        }
    }
}
