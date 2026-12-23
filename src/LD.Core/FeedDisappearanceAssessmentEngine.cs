using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Calculates apparent feed disappearance from measured offered, refused, and spilled amounts.
    /// It never assumes that disappearance equals voluntary intake or nutrient absorption.
    /// </summary>
    public sealed class FeedDisappearanceAssessmentEngine
    {
        /// <summary>
        /// Assesses measured losses against the exact immutable ration snapshot that was offered.
        /// Animal identity, simulation time, and ingredient quantities are taken from that event.
        /// </summary>
        public FeedDisappearanceRecord Assess(FeedConsumptionRecord offeredEvent,
            IEnumerable<FeedDisappearanceMeasurement> measurements)
        {
            if (offeredEvent == null) throw new ArgumentNullException(nameof(offeredEvent));
            return Assess(offeredEvent.AnimalId, offeredEvent.RecordedAt, offeredEvent.Ration, measurements);
        }

        public FeedDisappearanceRecord Assess(string animalId, SimulationTime recordedAt,
            IEnumerable<RationLine> offeredRation,
            IEnumerable<FeedDisappearanceMeasurement> measurements)
        {
            if (string.IsNullOrWhiteSpace(animalId))
                throw new ArgumentException("Animal ID is required.", nameof(animalId));
            if (offeredRation == null) throw new ArgumentNullException(nameof(offeredRation));
            if (measurements == null) throw new ArgumentNullException(nameof(measurements));

            var ration = offeredRation.ToArray();
            var measured = measurements.ToArray();
            if (ration.Length == 0 || ration.Any(x => x == null))
                throw new ArgumentException("At least one non-null offered ration line is required.", nameof(offeredRation));
            if (measured.Any(x => x == null))
                throw new ArgumentException("Measurements cannot contain null entries.", nameof(measurements));
            if (measured.Length != ration.Length)
                throw new ArgumentException("Exactly one refusal/spillage measurement is required for every offered ration line.", nameof(measurements));

            var byLine = new Dictionary<int, FeedDisappearanceMeasurement>();
            foreach (var item in measured)
            {
                if (item.LineNumber >= ration.Length)
                    throw new ArgumentOutOfRangeException(nameof(measurements), "A measurement refers to an unknown ration line.");
                if (byLine.ContainsKey(item.LineNumber))
                    throw new ArgumentException("A ration line can only have one measurement.", nameof(measurements));
                byLine.Add(item.LineNumber, item);
            }

            var result = new List<FeedDisappearanceLine>(ration.Length);
            for (var i = 0; i < ration.Length; i++)
            {
                if (!byLine.TryGetValue(i, out var item))
                    throw new ArgumentException("A ration line is missing its measurement.", nameof(measurements));
                var offered = ration[i].QuantityKgAsFed;
                var losses = item.RefusedKgAsFed + item.SpilledKgAsFed;
                if (double.IsInfinity(losses) || losses > offered)
                    throw new ArgumentOutOfRangeException(nameof(measurements),
                        "Measured refusal and spillage cannot exceed the offered quantity.");
                result.Add(new FeedDisappearanceLine(i, ration[i].Ingredient, offered,
                    item.RefusedKgAsFed, item.SpilledKgAsFed,
                    item.AllRefusalsAndSpillageMeasured));
            }

            EnsureFiniteTotals(result);
            return new FeedDisappearanceRecord(animalId.Trim(), recordedAt, result);
        }

        private static void EnsureFiniteTotals(IEnumerable<FeedDisappearanceLine> lines)
        {
            var totals = new[]
            {
                lines.Sum(x => x.OfferedKgAsFed),
                lines.Sum(x => x.RefusedKgAsFed),
                lines.Sum(x => x.SpilledKgAsFed),
                lines.Sum(x => x.ApparentDisappearanceKgAsFed),
                lines.Sum(x => x.ApparentDryMatterDisappearanceKg),
                lines.Sum(x => x.CrudeProteinInDisappearedFeedGrams),
                lines.Sum(x => x.MetabolizableEnergyInDisappearedFeedMj)
            };
            if (totals.Any(value => double.IsNaN(value) || double.IsInfinity(value)))
                throw new OverflowException("Feed disappearance totals exceed the supported numeric range.");
        }
    }
}
