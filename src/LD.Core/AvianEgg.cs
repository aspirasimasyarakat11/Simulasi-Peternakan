using System;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Persistent record for one bird egg. Parentage, fertility inspection, incubation,
    /// candling viability and hatch/failure outcomes are recorded independently.
    /// </summary>
    public sealed class AvianEgg
    {
        public Guid EggId { get; }
        public AnimalId DamId { get; }
        public string SpeciesCode { get; }
        public SimulationTime LaidAt { get; }
        public AnimalId? SireId { get; private set; }
        public AvianEggStatus Status { get; private set; }
        public SimulationTime? IncubationStartedAt { get; private set; }
        public SimulationTime? DueAt { get; private set; }
        public bool? LastEmbryoViability { get; private set; }
        public SimulationTime? LastCandledAt { get; private set; }
        public AnimalId? HatchlingId { get; private set; }
        public string OutcomeReason { get; private set; }

        public AvianEgg(Guid eggId, AnimalId damId, string speciesCode, SimulationTime laidAt)
        {
            if (eggId == Guid.Empty) throw new ArgumentException("Egg ID cannot be empty.", nameof(eggId));
            if (string.IsNullOrWhiteSpace(speciesCode)) throw new ArgumentException("Species code is required.", nameof(speciesCode));
            EggId = eggId;
            DamId = damId;
            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            LaidAt = laidAt;
            Status = AvianEggStatus.Laid;
        }

        public static AvianEgg Restore(Guid eggId, AnimalId damId, string speciesCode,
            SimulationTime laidAt, AnimalId? sireId, AvianEggStatus status,
            SimulationTime? incubationStartedAt, SimulationTime? dueAt,
            SimulationTime? lastCandledAt, bool? lastEmbryoViability,
            AnimalId? hatchlingId, string outcomeReason)
        {
            if (!Enum.IsDefined(typeof(AvianEggStatus), status))
                throw new ArgumentOutOfRangeException(nameof(status));
            bool hasIncubation = incubationStartedAt.HasValue && dueAt.HasValue;
            if (incubationStartedAt.HasValue != dueAt.HasValue)
                throw new ArgumentException("Incubation start and due time must be supplied together.");
            if (hasIncubation && (incubationStartedAt.Value < laidAt ||
                dueAt.Value <= incubationStartedAt.Value))
                throw new ArgumentException("Persisted incubation window is invalid.");
            if (lastCandledAt.HasValue != lastEmbryoViability.HasValue)
                throw new ArgumentException("Candling time and viability must be supplied together.");
            if (lastCandledAt.HasValue && (!hasIncubation ||
                lastCandledAt.Value < incubationStartedAt.Value ||
                lastCandledAt.Value > dueAt.Value))
                throw new ArgumentException("Persisted candling observation is outside incubation.");
            if ((status == AvianEggStatus.Fertilized || status == AvianEggStatus.Incubating ||
                 status == AvianEggStatus.Hatched || status == AvianEggStatus.Failed) != sireId.HasValue)
                throw new ArgumentException("Persisted sire identity does not match egg lifecycle state.");
            if ((status == AvianEggStatus.Incubating || status == AvianEggStatus.Hatched ||
                 status == AvianEggStatus.Failed) != hasIncubation)
                throw new ArgumentException("Persisted incubation window does not match egg lifecycle state.");
            if ((status == AvianEggStatus.Hatched) != hatchlingId.HasValue)
                throw new ArgumentException("Persisted hatchling identity does not match egg lifecycle state.");
            if (status == AvianEggStatus.Failed && lastEmbryoViability == true)
                throw new ArgumentException("A failed egg cannot have a last viable candling observation.");

            var egg = new AvianEgg(eggId, damId, speciesCode, laidAt);
            egg.SireId = sireId;
            egg.Status = status;
            egg.IncubationStartedAt = incubationStartedAt;
            egg.DueAt = dueAt;
            egg.LastCandledAt = lastCandledAt;
            egg.LastEmbryoViability = lastEmbryoViability;
            egg.HatchlingId = hatchlingId;
            egg.OutcomeReason = outcomeReason;
            return egg;
        }

        public void MarkFertilized(AnimalId sireId)
        {
            EnsureStatus(AvianEggStatus.Laid);
            if (sireId == DamId) throw new ArgumentException("Sire and dam must be different animals.", nameof(sireId));
            SireId = sireId;
            Status = AvianEggStatus.Fertilized;
        }

        public void MarkInfertile(string reason = "Confirmed infertile")
        {
            EnsureStatus(AvianEggStatus.Laid);
            Status = AvianEggStatus.Infertile;
            OutcomeReason = string.IsNullOrWhiteSpace(reason) ? "Confirmed infertile" : reason.Trim();
        }

        public void BeginIncubation(SimulationTime now, long incubationHours)
        {
            EnsureStatus(AvianEggStatus.Fertilized);
            if (now < LaidAt) throw new ArgumentOutOfRangeException(nameof(now));
            if (incubationHours <= 0) throw new ArgumentOutOfRangeException(nameof(incubationHours));
            IncubationStartedAt = now;
            DueAt = now.AddHours(incubationHours);
            Status = AvianEggStatus.Incubating;
        }

        public void RecordCandling(SimulationTime at, bool embryoViable)
        {
            EnsureStatus(AvianEggStatus.Incubating);
            if (at < IncubationStartedAt.Value || at > DueAt.Value)
                throw new ArgumentOutOfRangeException(nameof(at), "Candling must occur during incubation.");
            LastCandledAt = at;
            LastEmbryoViability = embryoViable;
            if (!embryoViable)
            {
                Status = AvianEggStatus.Failed;
                OutcomeReason = "Embryo non-viable at candling";
            }
        }

        public void Hatch(SimulationTime now, AnimalId hatchlingId)
        {
            EnsureStatus(AvianEggStatus.Incubating);
            if (now < DueAt.Value) throw new InvalidOperationException("Egg cannot hatch before its configured incubation due time.");
            if (LastEmbryoViability == false) throw new InvalidOperationException("A non-viable egg cannot hatch.");
            HatchlingId = hatchlingId;
            Status = AvianEggStatus.Hatched;
            OutcomeReason = "Hatched";
        }

        public void Fail(string reason)
        {
            if (Status != AvianEggStatus.Incubating)
                throw new InvalidOperationException("Only an incubating egg can be marked as failed.");
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Failure reason is required.", nameof(reason));
            Status = AvianEggStatus.Failed;
            OutcomeReason = reason.Trim();
        }

        private void EnsureStatus(AvianEggStatus expected)
        {
            if (Status != expected)
                throw new InvalidOperationException($"Egg transition requires status {expected}; current status is {Status}.");
        }
    }
}
