using System;

namespace LivestockDynasty.Core
{
    /// <summary>Starts a species-appropriate reproductive cycle after eligibility has been established.</summary>
    public sealed class ReproductionService
    {
        public ReproductiveCycle Begin(BreedingCandidate dam, BreedingCandidate sire,
            ReproductionProfile profile, SimulationTime now, Guid cycleId,
            ReproductiveRecoveryLedger recoveryLedger)
        {
            if (dam == null) throw new ArgumentNullException(nameof(dam));
            if (recoveryLedger == null) throw new ArgumentNullException(nameof(recoveryLedger));
            if (!recoveryLedger.IsEligible(dam.Identity.Id, now))
                throw new InvalidOperationException("Dam is still within the recorded postpartum recovery period.");
            return Begin(dam, sire, profile, now, cycleId);
        }

        public ReproductiveCycle Begin(BreedingCandidate dam, BreedingCandidate sire,
            ReproductionProfile profile, SimulationTime now, Guid cycleId)
        {
            if (dam == null) throw new ArgumentNullException(nameof(dam));
            if (sire == null) throw new ArgumentNullException(nameof(sire));
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (profile.CycleType != ReproductiveCycleType.Gestation ||
                profile.SpeciesCode == "chicken" || profile.SpeciesCode == "duck")
                throw new InvalidOperationException("Bird reproduction uses individual AvianEgg records, not mammalian gestation cycles.");
            if (dam.Identity.Sex != AnimalSex.Female || sire.Identity.Sex != AnimalSex.Male)
                throw new InvalidOperationException("Reproduction requires a female dam and male sire.");
            if (!string.Equals(dam.Identity.SpeciesCode, profile.SpeciesCode, StringComparison.Ordinal) ||
                !string.Equals(sire.Identity.SpeciesCode, profile.SpeciesCode, StringComparison.Ordinal))
                throw new InvalidOperationException("Parents and reproductive profile must belong to the same species.");
            if (dam.LifecycleStatus != AnimalLifecycleStatus.Alive || sire.LifecycleStatus != AnimalLifecycleStatus.Alive)
                throw new InvalidOperationException("Both parents must be alive.");
            if (dam.IsPregnant) throw new InvalidOperationException("Dam already has an active pregnancy or reproductive cycle.");

            if (!dam.Identity.BirthTimeKnown || !sire.Identity.BirthTimeKnown)
                throw new InvalidOperationException("Reproduction requires verified birth times for both parents.");
            if (!dam.Identity.TryGetAgeHours(now, out long damAge) ||
                !sire.Identity.TryGetAgeHours(now, out long sireAge))
                throw new InvalidOperationException("Current simulation time cannot precede either parent's birth time.");
            if (damAge < profile.MinimumFemaleAgeHours || sireAge < profile.MinimumMaleAgeHours)
                throw new InvalidOperationException("One or both parents have not reached the configured reproductive age.");
            if (now < dam.NextEligibleTime || now < sire.NextEligibleTime)
                throw new InvalidOperationException("One or both parents are in a reproductive recovery period.");

            return new ReproductiveCycle(cycleId, dam.Identity.Id, profile.SpeciesCode,
                profile.CycleType, now, profile.DurationHours, profile.ExpectedOffspringMinimum,
                profile.ExpectedOffspringMaximum, sire.Identity.Id);
        }
    }
}
