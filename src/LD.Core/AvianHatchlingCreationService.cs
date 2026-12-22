using System;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Creates a permanent individual only after a fertile egg reaches its configured due time.
    /// Sex remains Unknown unless a separate validated sexing observation supplies it.
    /// </summary>
    public sealed class AvianHatchlingCreationService
    {
        private readonly GenotypeInheritanceEngine _inheritance;

        public AvianHatchlingCreationService(GenotypeInheritanceEngine inheritance = null)
        {
            _inheritance = inheritance ?? new GenotypeInheritanceEngine();
        }

        public AvianHatchlingRecord Hatch(AvianEgg egg, AnimalIdentity dam, GenotypeProfile damGenotype,
            AnimalIdentity sire, GenotypeProfile sireGenotype, string farmId, string breedId,
            SimulationTime now, IAlleleRandomSource random, AnimalSex sex = AnimalSex.Unknown)
        {
            if (egg == null) throw new ArgumentNullException(nameof(egg));
            if (dam == null) throw new ArgumentNullException(nameof(dam));
            if (sire == null) throw new ArgumentNullException(nameof(sire));
            if (damGenotype == null) throw new ArgumentNullException(nameof(damGenotype));
            if (sireGenotype == null) throw new ArgumentNullException(nameof(sireGenotype));
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (string.IsNullOrWhiteSpace(farmId)) throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (string.IsNullOrWhiteSpace(breedId)) throw new ArgumentException("Breed assignment is required.", nameof(breedId));
            if (sex != AnimalSex.Unknown && sex != AnimalSex.Female && sex != AnimalSex.Male)
                throw new ArgumentOutOfRangeException(nameof(sex));
            if (egg.Status != AvianEggStatus.Incubating)
                throw new InvalidOperationException("Only an incubating egg can produce a hatchling.");
            if (!egg.SireId.HasValue) throw new InvalidOperationException("Egg has no recorded sire.");
            if (egg.DamId != dam.Id || egg.SireId.Value != sire.Id)
                throw new InvalidOperationException("Parent identities do not match the egg pedigree.");
            if (egg.SpeciesCode != dam.SpeciesCode || egg.SpeciesCode != sire.SpeciesCode)
                throw new InvalidOperationException("Egg and parent species must match.");
            if (!egg.DueAt.HasValue || now < egg.DueAt.Value)
                throw new InvalidOperationException("Egg has not reached its configured hatch time.");

            var hatchlingId = AnimalId.NewId();
            var identity = new AnimalIdentity(hatchlingId, egg.SpeciesCode, breedId, farmId,
                sex, now, dam.Id, sire.Id);
            var genotype = _inheritance.CreateOffspring(dam, damGenotype, sire, sireGenotype,
                hatchlingId, random);

            egg.Hatch(now, hatchlingId);
            return new AvianHatchlingRecord(egg.EggId, identity, genotype);
        }
    }
}