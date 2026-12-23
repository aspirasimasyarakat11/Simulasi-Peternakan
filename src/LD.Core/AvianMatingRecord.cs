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

        private AvianMatingRecord(Guid matingId, AnimalId damId, AnimalId sireId,
            string speciesCode, SimulationTime matedAt)
        {
            if (matingId == Guid.Empty) throw new ArgumentException("Mating ID cannot be empty.", nameof(matingId));
            if (damId == sireId) throw new ArgumentException("Dam and sire must be different animals.");
            if (string.IsNullOrWhiteSpace(speciesCode)) throw new ArgumentException("Species code is required.", nameof(speciesCode));
            speciesCode = speciesCode.Trim().ToLowerInvariant();
            if (speciesCode != "chicken" && speciesCode != "duck")
                throw new ArgumentException("Mating records support chicken and duck only.", nameof(speciesCode));
            MatingId = matingId;
            DamId = damId;
            SireId = sireId;
            SpeciesCode = speciesCode;
            MatedAt = matedAt;
        }

        public static AvianMatingRecord Restore(Guid matingId, AnimalId damId,
            AnimalId sireId, string speciesCode, SimulationTime matedAt)
        {
            return new AvianMatingRecord(matingId, damId, sireId, speciesCode, matedAt);
        }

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
            if (!dam.BirthTimeKnown || !sire.BirthTimeKnown)
                throw new InvalidOperationException("Avian mating requires verified birth times for both parents.");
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
