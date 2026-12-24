using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Calculates individual dry-matter feed conversion from actual logged feeding events.
    /// Events must belong to the animal and fall inside (previous weight, current weight].
    /// </summary>
    public sealed class AnimalFeedConversionAssessmentEngine
    {
        public AnimalFeedConversionAssessment Assess(AnimalIdentity identity,
            AnimalWeightObservation previousWeight, AnimalWeightObservation currentWeight,
            IEnumerable<FeedConsumptionRecord> feedingEvents)
        {
            if (identity == null) throw new ArgumentNullException(nameof(identity));
            if (previousWeight == null) throw new ArgumentNullException(nameof(previousWeight));
            if (currentWeight == null) throw new ArgumentNullException(nameof(currentWeight));
            if (feedingEvents == null) throw new ArgumentNullException(nameof(feedingEvents));
            if (previousWeight.AnimalId != identity.Id || currentWeight.AnimalId != identity.Id)
                throw new InvalidOperationException("Weight observations must belong to the assessed animal.");
            if (currentWeight.ObservedAt <= previousWeight.ObservedAt)
                throw new InvalidOperationException("Current weight must be observed after previous weight.");
            if (identity.BirthTimeKnown &&
                (previousWeight.ObservedAt < identity.BirthTime || currentWeight.ObservedAt < identity.BirthTime))
                throw new InvalidOperationException("Weight observations cannot predate the animal's birth.");

            var events = feedingEvents.ToArray();
            double asFedKg = 0;
            double dryMatterKg = 0;
            decimal totalCost = 0;
            foreach (var feeding in events)
            {
                if (feeding == null) throw new ArgumentException("Feeding events cannot contain null entries.", nameof(feedingEvents));
                if (!AnimalId.TryParse(feeding.AnimalId, out var feedAnimalId) || feedAnimalId != identity.Id)
                    throw new InvalidOperationException("Every feeding event must belong to the assessed animal.");
                if (feeding.RecordedAt <= previousWeight.ObservedAt || feeding.RecordedAt > currentWeight.ObservedAt)
                    throw new InvalidOperationException("Every feeding event must fall inside the measured growth interval.");

                asFedKg += feeding.TotalQuantityKgAsFed;
                if (double.IsNaN(asFedKg) || double.IsInfinity(asFedKg))
                    throw new ArgumentOutOfRangeException(nameof(feedingEvents), "Total as-fed quantity must be finite.");
                foreach (var line in feeding.Ration)
                {
                    dryMatterKg += line.Ingredient.GetDryMatterKg(line.QuantityKgAsFed);
                    if (double.IsNaN(dryMatterKg) || double.IsInfinity(dryMatterKg))
                        throw new ArgumentOutOfRangeException(nameof(feedingEvents), "Total dry matter must be finite.");
                }
                try
                {
                    totalCost = checked(totalCost + feeding.TotalCost);
                }
                catch (OverflowException)
                {
                    throw new ArgumentOutOfRangeException(nameof(feedingEvents), "Total feed cost exceeds supported currency range.");
                }
            }

            return new AnimalFeedConversionAssessment(identity.Id,
                previousWeight.ObservedAt, currentWeight.ObservedAt,
                currentWeight.WeightKg - previousWeight.WeightKg,
                asFedKg, dryMatterKg, totalCost, events.Length);
        }
    }
}
