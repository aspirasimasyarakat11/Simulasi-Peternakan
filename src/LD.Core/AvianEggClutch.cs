using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>A traceable clutch grouping; each egg retains its own fertility and hatch outcome.</summary>
    public sealed class AvianEggClutch
    {
        private readonly List<AvianEgg> _eggs = new List<AvianEgg>();
        private readonly HashSet<Guid> _eggIds = new HashSet<Guid>();

        public Guid ClutchId { get; }
        public AnimalId DamId { get; }
        public string SpeciesCode { get; }
        public SimulationTime StartedAt { get; }
        public IReadOnlyList<AvianEgg> Eggs => _eggs.AsReadOnly();
        public int HatchedCount => _eggs.Count(x => x.Status == AvianEggStatus.Hatched);
        public int FailedCount => _eggs.Count(x => x.Status == AvianEggStatus.Failed);
        public int InfertileCount => _eggs.Count(x => x.Status == AvianEggStatus.Infertile);

        public AvianEggClutch(Guid clutchId, AnimalId damId, string speciesCode, SimulationTime startedAt)
        {
            if (clutchId == Guid.Empty) throw new ArgumentException("Clutch ID cannot be empty.", nameof(clutchId));
            if (string.IsNullOrWhiteSpace(speciesCode)) throw new ArgumentException("Species code is required.", nameof(speciesCode));
            ClutchId = clutchId;
            DamId = damId;
            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            StartedAt = startedAt;
        }

        public void AddEgg(AvianEgg egg)
        {
            if (egg == null) throw new ArgumentNullException(nameof(egg));
            if (egg.DamId != DamId || egg.SpeciesCode != SpeciesCode)
                throw new InvalidOperationException("Egg dam and species must match the clutch.");
            if (egg.LaidAt < StartedAt)
                throw new InvalidOperationException("Egg cannot be laid before the clutch starts.");
            if (!_eggIds.Add(egg.EggId))
                throw new InvalidOperationException("Egg is already registered in this clutch.");
            _eggs.Add(egg);
        }
    }
}
