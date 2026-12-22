using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>Creates a permanent individual identity only for a breed in the sourced playable catalogue.</summary>
    public sealed class AnimalRegistrationService
    {
        private readonly LivestockBreedCatalog _breeds;

        public AnimalRegistrationService(LivestockBreedCatalog breeds)
        {
            _breeds = breeds ?? throw new ArgumentNullException(nameof(breeds));
        }

        public AnimalIdentity Register(string speciesCode, string breedId, string farmId,
            AnimalSex sex, SimulationTime birthTime, AnimalId? damId = null, AnimalId? sireId = null)
        {
            if (string.IsNullOrWhiteSpace(speciesCode))
                throw new ArgumentException("Species code is required.", nameof(speciesCode));
            if (string.IsNullOrWhiteSpace(breedId))
                throw new ArgumentException("Breed ID is required.", nameof(breedId));
            if (!_breeds.TryGet(speciesCode, breedId, out var breed))
                throw new InvalidOperationException("Breed is not present in the sourced catalogue for this species.");
            return new AnimalIdentity(AnimalId.NewId(), breed.SpeciesCode, breed.BreedId,
                farmId, sex, birthTime, damId, sireId);
        }

        public AnimalIdentity Register(string speciesCode, string breedId, string farmId,
            AnimalSex sex, SimulationTime birthTime, AnimalOwnershipLedger ownershipLedger,
            SimulationTime registeredAt, AnimalId? damId = null, AnimalId? sireId = null)
        {
            if (ownershipLedger == null) throw new ArgumentNullException(nameof(ownershipLedger));
            var animal = Register(speciesCode, breedId, farmId, sex, birthTime, damId, sireId);
            ownershipLedger.RegisterInitialOwner(animal.Id, farmId, registeredAt);
            return animal;
        }
    }
}