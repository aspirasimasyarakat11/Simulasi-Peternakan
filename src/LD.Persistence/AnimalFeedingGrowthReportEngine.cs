using System;
using System.Collections.Generic;
using System.Linq;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Builds an individual report from feed history and two measured condition observations.</summary>
    public sealed class AnimalFeedingGrowthReportEngine
    {
        public AnimalFeedingGrowthReport Build(AnimalIdentity animal,
            AnimalConditionSnapshot previous, AnimalConditionSnapshot current,
            IEnumerable<AnimalFeedConsumptionSummary> feedingEvents,
            IEnumerable<AnimalFeedDisappearanceSummary> disappearanceEvents)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (previous == null) throw new ArgumentNullException(nameof(previous));
            if (current == null) throw new ArgumentNullException(nameof(current));
            if (feedingEvents == null) throw new ArgumentNullException(nameof(feedingEvents));
            if (disappearanceEvents == null) throw new ArgumentNullException(nameof(disappearanceEvents));

            var trend = new AnimalGrowthTrendEngine().Assess(animal, previous, current);
            var startHour = previous.ObservedAt.TotalHours;
            var endHour = current.ObservedAt.TotalHours;
            var feed = feedingEvents.ToArray();
            var disappearance = disappearanceEvents.ToArray();

            if (feed.Any(x => x == null) || disappearance.Any(x => x == null))
                throw new ArgumentException("Feed history cannot contain null records.");
            if (feed.Any(x => x.AnimalId != animal.Id.ToString()) ||
                disappearance.Any(x => x.AnimalId != animal.Id.ToString()))
                throw new InvalidOperationException("Every feed history record must belong to the reported animal.");
            var eventFarms = feed.Select(x => x.FarmId)
                .Concat(disappearance.Select(x => x.FarmId))
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.Ordinal).ToArray();
            if (eventFarms.Length > 1)
                throw new InvalidOperationException("A growth report cannot combine feed events from multiple farms.");
            if (feed.Any(x => x.SimulationHour < 0) || disappearance.Any(x => x.SimulationHour < 0))
                throw new InvalidOperationException("Feed history simulation hours cannot be negative.");
            if (feed.Any(x => string.IsNullOrWhiteSpace(x.EventId)) ||
                disappearance.Any(x => string.IsNullOrWhiteSpace(x.EventId)))
                throw new InvalidOperationException("Feed history event IDs are required.");
            if (feed.Select(x => x.EventId).Distinct(StringComparer.Ordinal).Count() != feed.Length ||
                disappearance.Select(x => x.EventId).Distinct(StringComparer.Ordinal).Count() != disappearance.Length)
                throw new InvalidOperationException("Duplicate feed history events cannot be aggregated.");
            if (feed.Any(x => string.IsNullOrWhiteSpace(x.FarmId) ||
                string.IsNullOrWhiteSpace(x.CurrencyCode) || x.CurrencyCode.Trim().Length != 3 ||
                string.IsNullOrWhiteSpace(x.ReferenceCode) || x.TotalQuantityKgAsFed <= 0 ||
                double.IsNaN(x.TotalQuantityKgAsFed) || double.IsInfinity(x.TotalQuantityKgAsFed) ||
                x.TotalCost < 0))
                throw new InvalidOperationException("Feeding history contains invalid quantity, cost, farm, currency, or reference data.");
            if (disappearance.Any(x => string.IsNullOrWhiteSpace(x.FarmId) ||
                string.IsNullOrWhiteSpace(x.ReferenceCode) || x.TotalOfferedKgAsFed < 0 ||
                x.TotalRefusedKgAsFed < 0 || x.TotalSpilledKgAsFed < 0 ||
                x.TotalApparentDisappearanceKgAsFed < 0 ||
                x.TotalApparentDryMatterDisappearanceKg < 0 ||
                x.TotalCrudeProteinDisappearedGrams < 0 ||
                x.TotalMetabolizableEnergyDisappearedMj < 0 ||
                !IsFinite(x.TotalOfferedKgAsFed) || !IsFinite(x.TotalRefusedKgAsFed) ||
                !IsFinite(x.TotalSpilledKgAsFed) || !IsFinite(x.TotalApparentDisappearanceKgAsFed) ||
                !IsFinite(x.TotalApparentDryMatterDisappearanceKg) ||
                !IsFinite(x.TotalCrudeProteinDisappearedGrams) ||
                !IsFinite(x.TotalMetabolizableEnergyDisappearedMj)))
                throw new InvalidOperationException("Feed-disappearance history contains invalid measured quantities.");

            var windowFeed = feed.Where(x => x.SimulationHour >= startHour && x.SimulationHour <= endHour).ToArray();
            var windowDisappearance = disappearance
                .Where(x => x.SimulationHour >= startHour && x.SimulationHour <= endHour).ToArray();

            var currencies = windowFeed.Select(x => x.CurrencyCode).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (currencies.Length > 1)
                throw new InvalidOperationException("A report window cannot aggregate feed costs in multiple currencies.");

            var offeredKg = windowFeed.Sum(x => x.TotalQuantityKgAsFed);
            if (!IsFinite(offeredKg))
                throw new OverflowException("Offered-feed quantity total exceeds the supported numeric range.");

            decimal totalCost = 0m;
            foreach (var item in windowFeed)
                totalCost = checked(totalCost + item.TotalCost);

            var apparentKg = windowDisappearance.Sum(x => x.TotalApparentDisappearanceKgAsFed);
            var apparentDryMatterKg = windowDisappearance.Sum(x => x.TotalApparentDryMatterDisappearanceKg);
            var crudeProteinGrams = windowDisappearance.Sum(x => x.TotalCrudeProteinDisappearedGrams);
            var metabolizableEnergyMj = windowDisappearance.Sum(x => x.TotalMetabolizableEnergyDisappearedMj);
            if (!IsFinite(apparentKg) || !IsFinite(apparentDryMatterKg) ||
                !IsFinite(crudeProteinGrams) || !IsFinite(metabolizableEnergyMj))
                throw new OverflowException("Feed-disappearance nutrient totals exceed the supported numeric range.");

            var fullyMeasuredCount = windowDisappearance.Count(x => x.AllLossesMeasured);
            var allLossesMeasured = windowDisappearance.Length > 0 &&
                fullyMeasuredCount == windowDisappearance.Length;

            decimal? costPerObservedGain = null;
            double? apparentDryMatterPerObservedGain = null;
            if (trend.WeightChangeKg > 0)
            {
                if (windowFeed.Length > 0)
                    costPerObservedGain = totalCost / (decimal)trend.WeightChangeKg;
                // This is deliberately labelled apparent disappearance, never FCR/intake.
                if (allLossesMeasured)
                    apparentDryMatterPerObservedGain = apparentDryMatterKg / trend.WeightChangeKg;
            }

            return new AnimalFeedingGrowthReport(animal.Id.ToString(), startHour, endHour,
                trend, windowFeed.Length, offeredKg, totalCost,
                currencies.Length == 0 ? null : currencies[0],
                windowDisappearance.Length, apparentKg, apparentDryMatterKg,
                crudeProteinGrams, metabolizableEnergyMj, fullyMeasuredCount,
                allLossesMeasured, costPerObservedGain, apparentDryMatterPerObservedGain);
        }

        private static bool IsFinite(double value) =>
            !double.IsNaN(value) && !double.IsInfinity(value);
    }
}