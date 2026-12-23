using System;

namespace LivestockDynasty.Core
{
    /// <summary>Calculates observed weight change from two dated condition snapshots.</summary>
    public sealed class AnimalGrowthTrendEngine
    {
        public AnimalGrowthTrend Assess(AnimalIdentity identity,
            AnimalConditionSnapshot previous, AnimalConditionSnapshot current)
        {
            if (identity == null) throw new ArgumentNullException(nameof(identity));
            if (previous == null) throw new ArgumentNullException(nameof(previous));
            if (current == null) throw new ArgumentNullException(nameof(current));
            if (previous.AnimalId != identity.Id || current.AnimalId != identity.Id)
                throw new InvalidOperationException("Both condition snapshots must belong to the supplied animal.");
            if (previous.ObservedAt < identity.BirthTime || current.ObservedAt < identity.BirthTime)
                throw new InvalidOperationException("A growth observation cannot predate the animal's birth.");
            if (current.ObservedAt <= previous.ObservedAt)
                throw new InvalidOperationException("The current observation must be later than the previous observation.");

            return new AnimalGrowthTrend(identity.Id, previous.ObservedAt, current.ObservedAt,
                previous.LiveWeightKg, current.LiveWeightKg);
        }
    }
}
