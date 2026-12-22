using System;

namespace LivestockDynasty.Core
{
    /// <summary>Per-bird laying clock. Every scheduled attempt is accounted for, including skipped lays.</summary>
    public sealed class AvianLayingSchedule
    {
        public AnimalId DamId { get; }
        public string SpeciesCode { get; }
        public SimulationTime NextLayAt { get; private set; }
        public SimulationTime? LastAttemptAt { get; private set; }
        public int EggsLaid { get; private set; }
        public int AttemptsSkipped { get; private set; }

        public AvianLayingSchedule(AnimalId damId, string speciesCode, SimulationTime firstDueAt)
        {
            if (speciesCode != "chicken" && speciesCode != "duck")
                throw new ArgumentException("Laying schedule supports chicken and duck only.", nameof(speciesCode));
            DamId = damId;
            SpeciesCode = speciesCode;
            NextLayAt = firstDueAt;
        }

        internal void RecordAttempt(SimulationTime scheduledAt, long intervalHours, bool laid)
        {
            if (scheduledAt != NextLayAt) throw new InvalidOperationException("Attempt does not match the next scheduled laying time.");
            LastAttemptAt = scheduledAt;
            if (laid) EggsLaid = checked(EggsLaid + 1);
            else AttemptsSkipped = checked(AttemptsSkipped + 1);
            NextLayAt = NextLayAt.AddHours(intervalHours);
        }
    }
}
