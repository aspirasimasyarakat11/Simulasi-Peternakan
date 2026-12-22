using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>Deterministic fertilization assessment based on recorded mating exposure and a profile input.</summary>
    public sealed class AvianFertilizationService
    {
        public AvianFertilizationResult Assess(AvianEgg egg,
            IEnumerable<AvianMatingRecord> matingRecords,
            AvianFertilityProfile profile, long worldSeed)
        {
            if (egg == null) throw new ArgumentNullException(nameof(egg));
            if (matingRecords == null) throw new ArgumentNullException(nameof(matingRecords));
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (egg.Status != AvianEggStatus.Laid)
                throw new InvalidOperationException("Only a newly laid egg can be assessed for fertilization.");
            if (egg.SpeciesCode != profile.SpeciesCode)
                throw new InvalidOperationException("Egg and fertility profile species must match.");

            var mating = matingRecords
                .Where(x => x != null && x.DamId == egg.DamId && x.SpeciesCode == egg.SpeciesCode &&
                    x.MatedAt <= egg.LaidAt &&
                    egg.LaidAt.TotalHours - x.MatedAt.TotalHours <= profile.SpermStorageWindowHours)
                .OrderByDescending(x => x.MatedAt.TotalHours)
                .ThenBy(x => x.MatingId)
                .FirstOrDefault();

            if (mating == null)
            {
                egg.MarkInfertile("No eligible mating exposure within configured fertility window");
                return new AvianFertilizationResult(false, null, egg.OutcomeReason);
            }

            if (Roll(egg.EggId, worldSeed) < profile.FertilizationProbability)
            {
                egg.MarkFertilized(mating.SireId);
                return new AvianFertilizationResult(true, mating.SireId, "Fertilized");
            }

            egg.MarkInfertile("Fertilization probability roll was unsuccessful");
            return new AvianFertilizationResult(false, null, egg.OutcomeReason);
        }

        private static double Roll(Guid eggId, long worldSeed)
        {
            byte[] bytes = eggId.ToByteArray();
            ulong eggBits = 0;
            for (int i = 0; i < 8; i++)
                eggBits |= (ulong)bytes[i] << (i * 8);
            ulong state = eggBits ^ unchecked((ulong)worldSeed);
            state += 0x9E3779B97F4A7C15UL;
            state = (state ^ (state >> 30)) * 0xBF58476D1CE4E5B9UL;
            state = (state ^ (state >> 27)) * 0x94D049BB133111EBUL;
            state ^= state >> 31;
            return (state >> 11) * (1.0 / 9007199254740992.0);
        }
    }
}
