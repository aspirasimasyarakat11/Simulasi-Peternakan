using System;
using System.Collections.Generic;\nusing System.Linq;\nusing System.Threading;
using System.Threading.Tasks;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Composes the farm-wide cash ledger with species-attributed realized operating
    /// results for the same selected farm and simulation-hour window.
    /// </summary>
    public sealed class SqliteFarmOperationsDashboardService
    {
        private readonly SqliteFarmEconomicDashboardService _farmFinance;
        private readonly SqliteSpeciesOperatingResultService _speciesResults;\n        private readonly SqliteAnimalSaleHistoryStore _animalSales;\n        private readonly SqliteAnimalRealizedProfitabilityHistoryService _animalProfitability;

        public SqliteFarmOperationsDashboardService(SqliteDatabase database)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            _farmFinance = new SqliteFarmEconomicDashboardService(database);
            _speciesResults = new SqliteSpeciesOperatingResultService(database);\n            _animalSales = new SqliteAnimalSaleHistoryStore(database);\n            _animalProfitability = new SqliteAnimalRealizedProfitabilityHistoryService(database);
        }

        public async Task<FarmOperationsDashboardSnapshot> GetSnapshotAsync(
            string farmId, long windowStartHour, long windowEndHour,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (windowStartHour < 0 || windowEndHour < windowStartHour)
                throw new ArgumentOutOfRangeException(nameof(windowEndHour),
                    "Farm operations dashboard window must be a valid non-negative interval.");

            string selectedFarm = farmId.Trim();
            Task<FarmEconomicDashboardSnapshot> financeTask =
                _farmFinance.GetSnapshotAsync(selectedFarm, windowStartHour,
                    windowEndHour, cancellationToken);
            Task<System.Collections.Generic.IReadOnlyList<SpeciesOperatingResult>> speciesTask =
                _speciesResults.GetFarmSummaryAsync(selectedFarm, windowStartHour,
                    windowEndHour, cancellationToken);

            await Task.WhenAll(financeTask, speciesTask).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();

            return new FarmOperationsDashboardSnapshot(
                await financeTask.ConfigureAwait(false),
                await speciesTask.ConfigureAwait(false));
        }
    }
}