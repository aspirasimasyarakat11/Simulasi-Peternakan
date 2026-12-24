using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Reads immutable farm histories and builds a report from the latest two recorded
    /// condition observations. It never substitutes estimates for missing measurements.
    /// </summary>
    public sealed class SqliteAnimalFeedingGrowthReportService
    {
        private readonly SqliteAnimalHealthStore _health;
        private readonly SqliteAnimalFeedConsumptionStore _feeding;
        private readonly SqliteAnimalFeedDisappearanceStore _disappearance;

        public SqliteAnimalFeedingGrowthReportService(SqliteAnimalHealthStore health,
            SqliteAnimalFeedConsumptionStore feeding, SqliteAnimalFeedDisappearanceStore disappearance)
        {
            _health = health ?? throw new ArgumentNullException(nameof(health));
            _feeding = feeding ?? throw new ArgumentNullException(nameof(feeding));
            _disappearance = disappearance ?? throw new ArgumentNullException(nameof(disappearance));
        }

        public async Task<AnimalFeedingGrowthReport> BuildLatestAsync(AnimalIdentity animal,
            string farmId, CancellationToken cancellationToken = default)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));

            var farm = farmId.Trim();
            var conditions = await _health.ReadConditionsByAnimalAsync(animal.Id, cancellationToken)
                .ConfigureAwait(false);
            var window = conditions.Where(x => string.Equals(x.FarmId, farm, StringComparison.Ordinal))
                .OrderBy(x => x.ObservedAt.TotalHours).ToArray();
            if (window.Length < 2)
                throw new InvalidOperationException("At least two measured condition observations are required for this animal and farm.");

            var previous = ToSnapshot(window[window.Length - 2]);
            var current = ToSnapshot(window[window.Length - 1]);
            // Scope the database read itself to the selected farm. This avoids loading
            // another farm's history into memory before filtering the report window.
            var farmFeeding = await _feeding.ReadByAnimalAndFarmAsync(
                animal.Id.ToString(), farm, cancellationToken).ConfigureAwait(false);
            var disappearance = await _disappearance.ReadByAnimalAsync(animal.Id.ToString(), cancellationToken)
                .ConfigureAwait(false);
            var farmDisappearance = disappearance
                .Where(x => string.Equals(x.FarmId, farm, StringComparison.Ordinal)).ToArray();

            return new AnimalFeedingGrowthReportEngine().Build(animal, previous, current,
                farmFeeding, farmDisappearance);
        }

        private static AnimalConditionSnapshot ToSnapshot(PersistedAnimalConditionSnapshot value)
        {
            return new AnimalConditionSnapshot(value.AnimalId, value.ObservedAt, value.LiveWeightKg,
                value.BodyConditionScore, value.HealthScore, value.HydrationScore, value.StressScore);
        }
    }
}
