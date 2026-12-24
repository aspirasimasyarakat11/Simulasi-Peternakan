using System;
using System.Collections.Generic;
using System.Linq;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public sealed class PigletCareRecord
    {
        public AnimalId PigletId { get; }
        public AnimalId GeneticDamId { get; }
        public AnimalId GeneticSireId { get; }
        public AnimalId NursingDamId { get; private set; }
        public SimulationTime BornAt { get; }
        public double BirthWeightKg { get; }
        public SimulationTime LastCareEventAt { get; private set; }
        public bool ColostrumRecorded { get; private set; }
        public bool IsAlive { get; private set; } = true;
        public string MortalityReason { get; private set; }

        internal PigletCareRecord(AnimalIdentity piglet, double birthWeightKg)
        {
            PigletId = piglet.Id;
            GeneticDamId = piglet.DamId.Value;
            GeneticSireId = piglet.SireId.Value;
            NursingDamId = GeneticDamId;
            BornAt = piglet.BirthTime;
            BirthWeightKg = birthWeightKg;
            LastCareEventAt = piglet.BirthTime;
        }

        public void RecordColostrum(SimulationTime at)
        {
            EnsureAliveAndChronological(at);
            if (ColostrumRecorded) throw new InvalidOperationException("Colostrum intake is already recorded.");
            ColostrumRecorded = true;
            LastCareEventAt = at;
        }

        public void FosterTo(AnimalIdentity fosterSow, bool fosterSowIsAlive, SimulationTime at)
        {
            if (fosterSow == null) throw new ArgumentNullException(nameof(fosterSow));
            if (fosterSow.SpeciesCode != "pig" || fosterSow.Sex != AnimalSex.Female || !fosterSowIsAlive)
                throw new InvalidOperationException("A living female pig is required as nursing sow.");
            if (fosterSow.Id == PigletId)
                throw new InvalidOperationException("A piglet cannot be its own nursing sow.");
            EnsureAliveAndChronological(at);
            NursingDamId = fosterSow.Id;
            LastCareEventAt = at;
        }

        public void MarkDeceased(SimulationTime at, string reason)
        {
            EnsureAliveAndChronological(at);
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Mortality reason is required.", nameof(reason));
            IsAlive = false;
            MortalityReason = reason.Trim();
            LastCareEventAt = at;
        }

        private void EnsureAliveAndChronological(SimulationTime at)
        {
            if (!IsAlive) throw new InvalidOperationException("Piglet is no longer alive.");
            if (at < LastCareEventAt) throw new InvalidOperationException("Piglet care events must be chronological.");
        }
    }

    public sealed class PigLitter
    {
        private readonly List<PigletCareRecord> _piglets;
        public Guid LitterId { get; }
        public AnimalId SowId { get; }
        public AnimalId SireId { get; }
        public SimulationTime FarrowedAt { get; }
        public IReadOnlyList<PigletCareRecord> Piglets => _piglets.AsReadOnly();
        public int BornAliveCount => _piglets.Count(x => x.IsAlive || x.MortalityReason != null);
        public int CurrentlyAliveCount => _piglets.Count(x => x.IsAlive);

        internal PigLitter(Guid litterId, AnimalId sowId, AnimalId sireId,
            SimulationTime farrowedAt, IEnumerable<PigletCareRecord> piglets)
        {
            LitterId = litterId;
            SowId = sowId;
            SireId = sireId;
            FarrowedAt = farrowedAt;
            _piglets = piglets.ToList();
        }

        public PigletCareRecord GetPiglet(AnimalId pigletId)
        {
            var piglet = _piglets.SingleOrDefault(x => x.PigletId == pigletId);
            if (piglet == null) throw new KeyNotFoundException("Piglet is not part of this litter.");
            return piglet;
        }

        public void CrossFoster(AnimalId pigletId, AnimalIdentity fosterSow, bool fosterSowIsAlive, SimulationTime at) =>
            GetPiglet(pigletId).FosterTo(fosterSow, fosterSowIsAlive, at);
    }

    public sealed class PigLitterManagementService
    {
        public PigLitter CreateLitter(Guid litterId, AnimalIdentity sow, AnimalIdentity boar,
            SimulationTime farrowedAt, IReadOnlyDictionary<AnimalId, double> measuredBirthWeightsKg,
            IEnumerable<AnimalIdentity> piglets)
        {
            if (litterId == Guid.Empty) throw new ArgumentException("Litter ID is required.", nameof(litterId));
            if (sow == null) throw new ArgumentNullException(nameof(sow));
            if (boar == null) throw new ArgumentNullException(nameof(boar));
            if (measuredBirthWeightsKg == null) throw new ArgumentNullException(nameof(measuredBirthWeightsKg));
            if (piglets == null) throw new ArgumentNullException(nameof(piglets));
            if (sow.SpeciesCode != "pig" || sow.Sex != AnimalSex.Female ||
                boar.SpeciesCode != "pig" || boar.Sex != AnimalSex.Male)
                throw new InvalidOperationException("Litter requires a female pig sow and male pig sire.");
            if (!string.Equals(sow.FarmId, boar.FarmId, StringComparison.Ordinal))
                throw new InvalidOperationException("Litter parents must belong to the same farm.");
            if (farrowedAt < sow.BirthTime || farrowedAt < boar.BirthTime)
                throw new ArgumentException("Farrowing cannot precede either parent birth.", nameof(farrowedAt));

            var offspring = piglets.ToList();
            if (offspring.Count == 0) throw new ArgumentException("A litter must contain at least one piglet.", nameof(piglets));
            if (offspring.Any(x => x == null)) throw new ArgumentException("Piglets cannot contain null.", nameof(piglets));
            if (offspring.Select(x => x.Id).Distinct().Count() != offspring.Count)
                throw new InvalidOperationException("Piglet IDs must be unique within a litter.");
            if (offspring.Any(x => !string.Equals(x.FarmId, sow.FarmId, StringComparison.Ordinal)))
                throw new InvalidOperationException("Every piglet must belong to the litter's farm.");
            if (measuredBirthWeightsKg.Count != offspring.Count ||
                offspring.Any(x => !measuredBirthWeightsKg.ContainsKey(x.Id)))
                throw new ArgumentException("Birth weights must contain exactly one measurement for every piglet in this litter.", nameof(measuredBirthWeightsKg));

            var records = new List<PigletCareRecord>();
            foreach (var piglet in offspring)
            {
                if (piglet.SpeciesCode != "pig" || piglet.DamId != sow.Id || piglet.SireId != boar.Id)
                    throw new InvalidOperationException("Piglet identity must link to this litter's genetic parents.");
                if (piglet.BirthTime != farrowedAt)
                    throw new InvalidOperationException("Piglet birth time must match the litter farrowing time.");
                if (!measuredBirthWeightsKg.TryGetValue(piglet.Id, out var weight) ||
                    double.IsNaN(weight) || double.IsInfinity(weight) || weight <= 0)
                    throw new ArgumentException("Every piglet requires a measured positive birth weight.", nameof(measuredBirthWeightsKg));
                records.Add(new PigletCareRecord(piglet, weight));
            }
            return new PigLitter(litterId, sow.Id, boar.Id, farrowedAt, records);
        }
    }
}