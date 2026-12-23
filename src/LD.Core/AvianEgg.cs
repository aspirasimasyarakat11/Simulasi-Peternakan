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

        /// <summary>Rehydrates a persisted egg by replaying and validating its lifecycle state.</summary>
        public static AvianEgg Restore(Guid eggId, AnimalId damId, string speciesCode,
            SimulationTime laidAt, AvianEggStatus status, AnimalId? sireId,
            SimulationTime? incubationStartedAt, SimulationTime? dueAt,
            SimulationTime? lastCandledAt, bool? lastEmbryoViability,
            AnimalId? hatchlingId, string outcomeReason, SimulationTime lastEventAt)
        {
            var egg = new AvianEgg(eggId, damId, speciesCode, laidAt);
            switch (status)
            {
                case AvianEggStatus.Laid:
                    if (sireId.HasValue || incubationStartedAt.HasValue || dueAt.HasValue ||
                        lastCandledAt.HasValue || lastEmbryoViability.HasValue || hatchlingId.HasValue)
                        throw new ArgumentException("Laid egg snapshot contains later lifecycle fields.");
                    break;
                case AvianEggStatus.Fertilized:
                    egg.MarkFertilized(sireId ?? throw new ArgumentException("Fertilized egg requires a sire."));
                    break;
                case AvianEggStatus.Infertile:
                    if (sireId.HasValue || incubationStartedAt.HasValue || dueAt.HasValue ||
                        lastCandledAt.HasValue || lastEmbryoViability.HasValue || hatchlingId.HasValue)
                        throw new ArgumentException("Infertile egg snapshot contains incompatible lifecycle fields.");
                    egg.MarkInfertile(outcomeReason);
                    break;
                case AvianEggStatus.Incubating:
                case AvianEggStatus.Hatched:
                case AvianEggStatus.Failed:
                    egg.MarkFertilized(sireId ?? throw new ArgumentException("Incubating egg requires a sire."));
                    if (!incubationStartedAt.HasValue || !dueAt.HasValue ||
                        dueAt.Value <= incubationStartedAt.Value)
                        throw new ArgumentException("Incubation snapshot requires a positive incubation interval.");
                    egg.BeginIncubation(incubationStartedAt.Value,
                        dueAt.Value.TotalHours - incubationStartedAt.Value.TotalHours);
                    if (lastCandledAt.HasValue)
                    {
                        if (!lastEmbryoViability.HasValue)
                            throw new ArgumentException("Candling time requires a viability result.");
                        egg.RecordCandling(lastCandledAt.Value, lastEmbryoViability.Value);
                    }
                    else if (lastEmbryoViability.HasValue)
                    {
                        throw new ArgumentException("Candling viability requires a candling time.");
                    }

                    if (status == AvianEggStatus.Hatched)
                        egg.Hatch(lastEventAt, hatchlingId ?? throw new ArgumentException("Hatched egg requires a hatchling."));
                    else if (status == AvianEggStatus.Failed && egg.Status != AvianEggStatus.Failed)
                        egg.Fail(outcomeReason);
                    else if (status == AvianEggStatus.Incubating && egg.Status != AvianEggStatus.Incubating)
                        throw new ArgumentException("Incubating snapshot cannot contain a failed candling result.");
                    else if (status == AvianEggStatus.Failed && egg.HatchlingId.HasValue)
                        throw new ArgumentException("Failed egg cannot contain a hatchling.");
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(status));
            }

            if (status != AvianEggStatus.Hatched && hatchlingId.HasValue)
                throw new ArgumentException("Only a hatched egg may reference a hatchling.");
            if (lastEventAt < laidAt)
                throw new ArgumentOutOfRangeException(nameof(lastEventAt));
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
