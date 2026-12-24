using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Loads persisted realized production sales and settled direct expenses for one
    /// farm and one identical simulation-hour window, then projects the species result.
    /// Shared payroll and farm overhead remain unallocated and are not included.
    /// </summary>
    public sealed class SqliteSpeciesOperatingResultService
    {
        private readonly SqliteSpeciesProductionSalesStore _salesStore;
        private readonly SqliteSpeciesDirectExpenseStore _expenseStore;

        public SqliteSpeciesOperatingResultService(SqliteDatabase database)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            _salesStore = new SqliteSpeciesProductionSalesStore(database);
            _expenseStore = new SqliteSpeciesDirectExpenseStore(database);
        }

        /// <summary>
        /// Returns realized operating results grouped by species and currency.
        /// Revenue includes only completed production-lot sales; costs include only
        /// settled feed and veterinary debits linked to their source events.
        /// </summary>
        public async Task<IReadOnlyList<SpeciesOperatingResult>> GetFarmSummaryAsync(
            string farmId, long windowStartHour, long windowEndHour,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (windowStartHour < 0 || windowEndHour < windowStartHour)
                throw new ArgumentOutOfRangeException(nameof(windowEndHour),
                    "Species operating-result window must be a valid non-negative interval.");

            string selectedFarm = farmId.Trim();
            Task<IReadOnlyList<SpeciesProductionSalesSummary>> salesTask =
                _salesStore.GetFarmSummaryAsync(selectedFarm, windowStartHour,
                    windowEndHour, cancellationToken);
            Task<IReadOnlyList<SpeciesDirectExpenseSummary>> expensesTask =
                _expenseStore.GetFarmSummaryAsync(selectedFarm, windowStartHour,
                    windowEndHour, cancellationToken);

            await Task.WhenAll(salesTask, expensesTask).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();

            return SpeciesOperatingResultProjector.Project(
                await salesTask.ConfigureAwait(false),
                await expensesTask.ConfigureAwait(false));
        }
    }
}