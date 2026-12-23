using System;
using System.Collections.Generic;

namespace LivestockDynasty.Core
{
    /// <summary>Processes due laying events for one living hen/duck; all biological thresholds are profile inputs.</summary>
    public sealed class AvianLayingService
    {
        public AvianLayingResult ProcessDue(AnimalIdentity bird, AnimalLifecycleStatus lifecycleStatus,
            AnimalConditionSnapshot condition, AvianLayingProfile profile,
            AvianLayingSchedule schedule, AvianEggClutch clutch,
            SimulationTime now, int maximumAttempts = 100)
        {
            if (bird == null) throw new ArgumentNullException(nameof(bird));
            if (condition == null) throw new ArgumentNullException(nameof(condition));
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (schedule == null) throw new ArgumentNullException(nameof(schedule));
            if (clutch == null) throw new ArgumentNullException(nameof(clutch));
            if (maximumAttempts < 1) throw new ArgumentOutOfRangeException(nameof(maximumAttempts));
            if (bird.Id != schedule.DamId || bird.Id != condition.AnimalId || bird.Id != clutch.DamId)
                throw new InvalidOperationException("Bird, condition, schedule, and clutch must belong to the same individual.");
            if (bird.SpeciesCode != profile.SpeciesCode || bird.SpeciesCode != schedule.SpeciesCode ||
                bird.SpeciesCode != clutch.SpeciesCode)
                throw new InvalidOperationException("Bird, laying profile, schedule, and clutch species must match.");
            if (bird.SpeciesCode != "chicken" && bird.SpeciesCode != "duck")
                throw new InvalidOperationException("Only chicken and domestic duck laying is supported.");
            if (bird.Sex != AnimalSex.Female)
                throw new InvalidOperationException("Only female birds can lay eggs.");
            if (!bird.BirthTimeKnown)
                throw new InvalidOperationException("Avian laying requires a verified birth time.");
            if (lifecycleStatus != AnimalLifecycleStatus.Alive)
                throw new InvalidOperationException("Only living birds can lay eggs.");
            if (condition.ObservedAt > now)
                throw new InvalidOperationException("Condition observation cannot be from the future.");
            if (!bird.TryGetAgeHours(now, out _))
                throw new ArgumentOutOfRangeException(nameof(now), "Laying cannot be processed before the bird's birth time.");

            if (schedule.NextLayAt < clutch.StartedAt)
                throw new InvalidOperationException("Laying schedule cannot precede the clutch start time.");

            var eggs = new List<AvianEgg>();
            var productionRecords = new List<AnimalProductionRecord>();
            var attemptRecords = new List<AvianLayingAttempt>();
            int skipped = 0;
            int attempts = 0;
            while (schedule.NextLayAt <= now && attempts < maximumAttempts)
            {
                SimulationTime scheduledAt = schedule.NextLayAt;
                if (scheduledAt < condition.ObservedAt)
                {
                    // Never infer historical laying eligibility from a later observation.
                    // Account for the missed opportunity as skipped, then catch the clock up.
                    skipped++;
                    attemptRecords.Add(new AvianLayingAttempt(
                        scheduledAt, profile.LayingIntervalHours, false, null));
                    schedule.RecordAttempt(scheduledAt, profile.LayingIntervalHours, false);
                    attempts++;
                    continue;
                }
                if (scheduledAt.TotalHours - condition.ObservedAt.TotalHours > profile.MaximumConditionAgeHours)
                    break;

                bool eligible = IsEligible(bird, condition, profile, scheduledAt);
                if (eligible)
                {
                    var egg = new AvianEgg(Guid.NewGuid(), bird.Id, bird.SpeciesCode, scheduledAt);
                    clutch.AddEgg(egg);
                    eggs.Add(egg);
                    productionRecords.Add(new AnimalProductionRecord(bird.Id, scheduledAt,
                        ProductionOutputType.Egg, 1, "egg", 0, clutch.ClutchId.ToString("N"), "laying"));
                    attemptRecords.Add(new AvianLayingAttempt(scheduledAt, profile.LayingIntervalHours, true, egg.EggId));
                }
                else
                {
                    skipped++;
                    attemptRecords.Add(new AvianLayingAttempt(scheduledAt, profile.LayingIntervalHours, false, null));
                }
                schedule.RecordAttempt(scheduledAt, profile.LayingIntervalHours, eligible);
                attempts++;
            }

            return new AvianLayingResult(eggs.AsReadOnly(), productionRecords.AsReadOnly(),
                attemptRecords.AsReadOnly(), skipped, schedule.NextLayAt <= now);
        }

        private static bool IsEligible(AnimalIdentity bird, AnimalConditionSnapshot condition,
            AvianLayingProfile profile, SimulationTime scheduledAt)
        {
            if (!bird.TryGetAgeHours(scheduledAt, out long ageHours))
                return false;
            long ageDays = ageHours / 24;
            return ageDays >= profile.MinimumLayingAgeDays &&
                condition.BodyConditionScore >= profile.MinimumBodyConditionScore &&
                condition.BodyConditionScore <= profile.MaximumBodyConditionScore &&
                condition.HealthScore >= profile.MinimumHealthScore &&
                condition.HydrationScore >= profile.MinimumHydrationScore &&
                condition.StressScore <= profile.MaximumStressScore;
        }
    }
}
