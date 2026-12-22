using System;

namespace LivestockDynasty.Core
{
    public enum AnimalSex { Unknown = 0, Female = 1, Male = 2 }
    public enum AnimalLifecycleStatus { Alive = 0, Deceased = 1, Sold = 2, Transferred = 3, Missing = 4 }

    /// <summary>Immutable identity facts; mutable biology and ownership live separately.</summary>
    public sealed class AnimalIdentity
    {
        public AnimalId Id { get; }
        public string SpeciesCode { get; }
        public string BreedId { get; }
        /// <summary>Farm at identity creation; current ownership is tracked by AnimalOwnershipLedger.</summary>
        public string FarmId { get; }
        public AnimalSex Sex { get; }
        public SimulationTime BirthTime { get; }
        public AnimalId? DamId { get; }
        public AnimalId? SireId { get; }

        public AnimalIdentity(AnimalId id, string speciesCode, string breedId, string farmId,
            AnimalSex sex, SimulationTime birthTime, AnimalId? damId = null, AnimalId? sireId = null)
        {
            if (string.IsNullOrWhiteSpace(speciesCode)) throw new ArgumentException("Species code is required.", nameof(speciesCode));
            if (string.IsNullOrWhiteSpace(breedId)) throw new ArgumentException("Breed ID is required.", nameof(breedId));
            if (string.IsNullOrWhiteSpace(farmId)) throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (damId.HasValue && damId.Value == id) throw new ArgumentException("Animal cannot be its own dam.", nameof(damId));
            if (sireId.HasValue && sireId.Value == id) throw new ArgumentException("Animal cannot be its own sire.", nameof(sireId));
            if (damId.HasValue && sireId.HasValue && damId.Value == sireId.Value)
                throw new ArgumentException("Dam and sire cannot be the same individual.", nameof(sireId));
            if (!Enum.IsDefined(typeof(AnimalSex), sex)) throw new ArgumentOutOfRangeException(nameof(sex));

            Id = id;
            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            BreedId = breedId.Trim();
            FarmId = farmId.Trim();
            Sex = sex;
            BirthTime = birthTime;
            DamId = damId;
            SireId = sireId;
        }
    }
}
