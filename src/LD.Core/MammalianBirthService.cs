using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Resolves a completed mammalian gestation into individually identified offspring.
    /// Species-specific litter ranges and gestation timing are supplied by the cycle profile.
    /// </summary>
    public sealed class MammalianBirthService
    {
        private readonly GenotypeInheritanceEngine _inheritance;

        public MammalianBirthService(GenotypeInheritanceEngine inheritance = null)
        {
            _inheritance = inheritance ?? new GenotypeInheritanceEngine();
        }

        public MammalianBirthRecord Deliver(
            ReproductiveCycle cycle,
            AnimalIdentity dam,
            GenotypeProfile damGenotype,
            AnimalIdentity sire,
            GenotypeProfile sireGenotype,
            string offspringBreedId,
            IEnumerable<AnimalSex> offspringSexes,
            SimulationTime at,
            IAlleleRandomSource random)
        {
            if (cycle == null) throw new ArgumentNullException(nameof(cycle));
            if (dam == null) throw new ArgumentNullException(nameof(dam));
            if (sire == null) throw new ArgumentNullException(nameof(sire));
            if (damGenotype == null) throw new ArgumentNullException(nameof(damGenotype));
            if (sireGenotype == null) throw new ArgumentNullException(nameof(sireGenotype));
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (string.IsNullOrWhiteSpace(offspringBreedId))
                throw new ArgumentException("Offspring breed ID is required.", nameof(offspringBreedId));
            if (offspringSexes == null) throw new ArgumentNullException(nameof(offspringSexes));
            if (cycle.CycleType != ReproductiveCycleType.Gestation ||
                cycle.SpeciesCode == "chicken" || cycle.SpeciesCode == "duck")
                throw new InvalidOperationException("Mammalian birth service cannot resolve avian egg reproduction.");
            if (cycle.Status != ReproductiveCycleStatus.InProgress || !cycle.IsDue(at))
                throw new InvalidOperationException("Gestation must be active and due before delivery.");
            if (cycle.DamId != dam.Id || !cycle.SireId.HasValue || cycle.SireId.Value != sire.Id)
                throw new InvalidOperationException("Parent identities do not match the gestation record.");
            if (dam.Sex != AnimalSex.Female || sire.Sex != AnimalSex.Male)
                throw new InvalidOperationException("Birth requires a female dam and male sire.");
            if (!string.Equals(dam.SpeciesCode, cycle.SpeciesCode, StringComparison.Ordinal) ||
                !string.Equals(sire.SpeciesCode, cycle.SpeciesCode, StringComparison.Ordinal))
                throw new InvalidOperationException("Parents and gestation must belong to the same species.");
            var sexes = offspringSexes.ToArray();
            if (sexes.Length < cycle.ExpectedOffspringMinimum || sexes.Length > cycle.ExpectedOffspringMaximum)
                throw new ArgumentOutOfRangeException(nameof(offspringSexes), "Litter size is outside the configured species range.");
            if (sexes.Any(s => !Enum.IsDefined(typeof(AnimalSex), s)))
                throw new ArgumentOutOfRangeException(nameof(offspringSexes), "Offspring sex value is invalid.");

            var offspring = new List<AnimalIdentity>(sexes.Length);
            var genotypes = new List<GenotypeProfile>(sexes.Length);
            for (int i = 0; i < sexes.Length; i++)
            {
                var id = AnimalId.NewId();
                var identity = new AnimalIdentity(id, cycle.SpeciesCode, offspringBreedId.Trim(),
                    dam.FarmId, sexes[i], at, dam.Id, sire.Id);
                var genotype = _inheritance.CreateOffspring(dam, damGenotype, sire, sireGenotype, id, random);
                offspring.Add(identity);
                genotypes.Add(genotype);
            }

            // Complete only after all offspring identities and genotypes have been created.
            cycle.Complete(at, offspring.Count);
            return new MammalianBirthRecord(cycle.CycleId, at, offspring, genotypes);
        }

        public MammalianBirthRecord Deliver(
            ReproductiveCycle cycle,
            AnimalIdentity dam,
            GenotypeProfile damGenotype,
            AnimalIdentity sire,
            GenotypeProfile sireGenotype,
            string offspringBreedId,
            IEnumerable<AnimalSex> offspringSexes,
            SimulationTime at,
            IAlleleRandomSource random,
            ReproductiveRecoveryLedger recoveryLedger,
            long postpartumRecoveryHours)
        {
            if (recoveryLedger == null) throw new ArgumentNullException(nameof(recoveryLedger));
            if (dam == null) throw new ArgumentNullException(nameof(dam));
            recoveryLedger.ValidateBirth(dam.Id, at, postpartumRecoveryHours);
            var birth = Deliver(cycle, dam, damGenotype, sire, sireGenotype,
                offspringBreedId, offspringSexes, at, random);
            recoveryLedger.RecordBirth(dam.Id, at, postpartumRecoveryHours);
            return birth;
        }
    }

    public sealed class MammalianBirthRecord
    {
        private readonly AnimalIdentity[] _offspring;
        private readonly GenotypeProfile[] _genotypes;

        public Guid CycleId { get; }
        public SimulationTime DeliveredAt { get; }
        public IReadOnlyList<AnimalIdentity> Offspring => Array.AsReadOnly(_offspring);
        public IReadOnlyList<GenotypeProfile> OffspringGenotypes => Array.AsReadOnly(_genotypes);

        internal MammalianBirthRecord(Guid cycleId, SimulationTime deliveredAt,
            IEnumerable<AnimalIdentity> offspring, IEnumerable<GenotypeProfile> genotypes)
        {
            CycleId = cycleId;
            DeliveredAt = deliveredAt;
            _offspring = offspring.ToArray();
            _genotypes = genotypes.ToArray();
        }
    }
}