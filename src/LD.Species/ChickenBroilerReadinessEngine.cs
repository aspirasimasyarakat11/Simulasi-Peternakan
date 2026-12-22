using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum ChickenBroilerReadinessStatus
    {
        BelowTarget = 0,
        MarketWindow = 1,
        BeyondReferenceWindow = 2
    }

    public sealed class ChickenBroilerReadinessAssessment
    {
        public long AgeDays { get; }
        public double LiveWeightKg { get; }
        public double LiveWeightPounds { get; }
        public ChickenBroilerReadinessStatus Status { get; }
        public bool IsWithinReferenceWeightRange { get; }

        internal ChickenBroilerReadinessAssessment(long ageDays, double weightKg,
            double weightPounds, ChickenBroilerReadinessStatus status, bool withinRange)
        {
            AgeDays = ageDays;
            LiveWeightKg = weightKg;
            LiveWeightPounds = weightPounds;
            Status = status;
            IsWithinReferenceWeightRange = withinRange;
        }
    }

    /// <summary>Benchmarks commercial broiler/fryer crosses; does not replace breed-specific growth curves.</summary>
    public sealed class ChickenBroilerReadinessEngine
    {
        private const double PoundsPerKilogram = 2.2046226218d;

        public ChickenBroilerReadinessAssessment Assess(AnimalIdentity bird,
            AnimalConditionSnapshot condition, SimulationTime now,
            SpeciesBiologyProfile profile)
        {
            if (bird == null) throw new ArgumentNullException(nameof(bird));
            if (condition == null) throw new ArgumentNullException(nameof(condition));
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (bird.SpeciesCode != "chicken")
                throw new InvalidOperationException("Broiler readiness applies to chickens only.");
            if (condition.AnimalId != bird.Id)
                throw new ArgumentException("Condition snapshot belongs to another bird.", nameof(condition));
            if (now < bird.BirthTime || now < condition.ObservedAt)
                throw new ArgumentException("Assessment time cannot precede bird birth or condition observation.");
            if (!profile.TryGetParameter("broiler_processing_age_min_weeks", out var minAge) ||
                !profile.TryGetParameter("broiler_processing_age_max_weeks", out var maxAge) ||
                !profile.TryGetParameter("broiler_live_weight_min_lb", out var minWeight) ||
                !profile.TryGetParameter("broiler_live_weight_max_lb", out var maxWeight))
                throw new InvalidOperationException("A complete broiler benchmark profile is required.");

            long ageDays = (now.TotalHours - bird.BirthTime.TotalHours) / 24;
            double weightPounds = condition.LiveWeightKg * PoundsPerKilogram;
            long minAgeDays = checked((long)Math.Round(minAge.Value * 7d));
            long maxAgeDays = checked((long)Math.Round(maxAge.Value * 7d));
            bool withinWeight = weightPounds >= minWeight.Value && weightPounds <= maxWeight.Value;
            ChickenBroilerReadinessStatus status;
            if (ageDays > maxAgeDays) status = ChickenBroilerReadinessStatus.BeyondReferenceWindow;
            else if (ageDays >= minAgeDays && withinWeight) status = ChickenBroilerReadinessStatus.MarketWindow;
            else status = ChickenBroilerReadinessStatus.BelowTarget;

            return new ChickenBroilerReadinessAssessment(ageDays, condition.LiveWeightKg,
                weightPounds, status, withinWeight);
        }
    }
}