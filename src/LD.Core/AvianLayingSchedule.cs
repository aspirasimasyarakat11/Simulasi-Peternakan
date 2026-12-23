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

        /// <summary>Restores a previously persisted schedule without replaying historical attempts.</summary>
        public static AvianLayingSchedule Restore(AnimalId damId, string speciesCode,
            SimulationTime nextLayAt, SimulationTime? lastAttemptAt,
            int eggsLaid, int attemptsSkipped)
        {
            if (eggsLaid < 0) throw new ArgumentOutOfRangeException(nameof(eggsLaid));
            if (attemptsSkipped < 0) throw new ArgumentOutOfRangeException(nameof(attemptsSkipped));
            if ((eggsLaid + (long)attemptsSkipped == 0) != !lastAttemptAt.HasValue)
                throw new ArgumentException("Schedule counters and last attempt time are inconsistent.");
            if (lastAttemptAt.HasValue && lastAttemptAt.Value >= nextLayAt)
                throw new ArgumentException("Last attempt must precede the next due time.");
            var schedule = new AvianLayingSchedule(damId, speciesCode, nextLayAt);
            schedule.LastAttemptAt = lastAttemptAt;
            schedule.EggsLaid = eggsLaid;
            schedule.AttemptsSkipped = attemptsSkipped;
            return schedule;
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
