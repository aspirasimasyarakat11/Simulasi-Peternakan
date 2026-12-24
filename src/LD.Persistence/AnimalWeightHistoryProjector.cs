using System;
using System.Collections.Generic;
using System.Linq;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Projects weight-only neonatal measurements and full measured condition snapshots
    /// into one provenance-preserving timeline. A later neonatal entry corrects the
    /// birth-weight projection without duplicating the birth point.
    /// </summary>
    public sealed class AnimalWeightHistoryProjector
    {
        public IReadOnlyList<AnimalWeightHistoryEntry> Build(AnimalId animalId, string farmId,
            IEnumerable<PigletNeonatalObservation> neonatalObservations,
            IEnumerable<PersistedAnimalConditionSnapshot> conditionSnapshots)
        {
            if (animalId == default) throw new ArgumentException("Animal ID is required.", nameof(animalId));
            if (string.IsNullOrWhiteSpace(farmId)) throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (neonatalObservations == null) throw new ArgumentNullException(nameof(neonatalObservations));
            if (conditionSnapshots == null) throw new ArgumentNullException(nameof(conditionSnapshots));

            var farm = farmId.Trim();
            var neonatal = neonatalObservations.ToArray();
            var conditions = conditionSnapshots.ToArray();
            if (neonatal.Any(x => x == null) || conditions.Any(x => x == null))
                throw new ArgumentException("Weight history cannot contain null source records.");

            var result = new List<AnimalWeightHistoryEntry>();
            var birthWeight = neonatal
                .Where(x => x.PigletId == animalId && string.Equals(x.FarmId, farm, StringComparison.Ordinal)
                    && x.BirthWeightKg.HasValue)
                .OrderBy(x => x.RecordedAt.TotalHours)
                .ThenBy(x => x.CreatedAtUtc)
                .LastOrDefault();

            if (birthWeight != null)
                result.Add(new AnimalWeightHistoryEntry(animalId, farm, birthWeight.BirthAt,
                    birthWeight.BirthWeightKg.Value, "piglet_birth_weight",
                    birthWeight.PigletId + ":" + birthWeight.BirthAt.TotalHours));

            foreach (var condition in conditions.Where(x => x.AnimalId == animalId &&
                string.Equals(x.FarmId, farm, StringComparison.Ordinal)))
                result.Add(new AnimalWeightHistoryEntry(animalId, farm, condition.ObservedAt,
                    condition.LiveWeightKg, "condition_snapshot",
                    condition.AnimalId + ":" + condition.ObservedAt.TotalHours));

            return result.OrderBy(x => x.ObservedAt.TotalHours)
                .ThenBy(x => x.SourceCode, StringComparer.Ordinal).ToArray();
        }

        /// <summary>Calculates observed ADG between consecutive measured points in a history.</summary>
        public IReadOnlyList<AnimalGrowthTrend> BuildTrends(AnimalIdentity identity,
            IReadOnlyList<AnimalWeightHistoryEntry> history)
        {
            if (identity == null) throw new ArgumentNullException(nameof(identity));
            if (history == null) throw new ArgumentNullException(nameof(history));
            if (history.Any(x => x == null)) throw new ArgumentException("Weight history cannot contain null entries.", nameof(history));
            if (history.Any(x => x.AnimalId != identity.Id))
                throw new InvalidOperationException("Every weight-history entry must belong to the supplied animal.");

            var ordered = history.OrderBy(x => x.ObservedAt.TotalHours)
                .ThenBy(x => x.SourceCode, StringComparer.Ordinal).ToArray();
            var engine = new AnimalGrowthTrendEngine();
            var trends = new List<AnimalGrowthTrend>();
            for (var i = 1; i < ordered.Length; i++)
            {
                var previous = ordered[i - 1];
                var current = ordered[i];
                if (current.ObservedAt <= previous.ObservedAt)
                    throw new InvalidOperationException("Weight history must have distinct, increasing observation times to calculate growth.");
                trends.Add(engine.Assess(identity,
                    new AnimalWeightObservation(previous.AnimalId, previous.ObservedAt, previous.WeightKg),
                    new AnimalWeightObservation(current.AnimalId, current.ObservedAt, current.WeightKg)));
            }
            return trends;
        }
    }
}