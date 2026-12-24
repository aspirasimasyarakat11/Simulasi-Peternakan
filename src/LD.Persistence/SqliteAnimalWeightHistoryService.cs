using System;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Reads one farm-scoped, provenance-preserving weight timeline for an animal.</summary>
    public sealed class SqliteAnimalWeightHistoryService
    {
        private readonly SqlitePigletNeonatalObservationStore _neonatal;
        private readonly SqliteAnimalHealthStore _health;

        public SqliteAnimalWeightHistoryService(SqlitePigletNeonatalObservationStore neonatal,
            SqliteAnimalHealthStore health)
        {
            _neonatal = neonatal ?? throw new ArgumentNullException(nameof(neonatal));
            _health = health ?? throw new ArgumentNullException(nameof(health));
        }

        public async Task<System.Collections.Generic.IReadOnlyList<AnimalWeightHistoryEntry>> ReadAsync(
            AnimalId animalId, string farmId, CancellationToken cancellationToken = default)
        {
            if (animalId == default) throw new ArgumentException("Animal ID is required.", nameof(animalId));
            if (string.IsNullOrWhiteSpace(farmId)) throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var neonatal = await _neonatal.ReadByFarmAsync(farmId, cancellationToken).ConfigureAwait(false);
            var conditions = await _health.ReadConditionsByAnimalAndFarmAsync(animalId, farmId, cancellationToken).ConfigureAwait(false);
            return new AnimalWeightHistoryProjector().Build(animalId, farmId, neonatal, conditions);
        }
    }
}