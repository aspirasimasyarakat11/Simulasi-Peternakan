using System;
using System.Threading;
using System.Threading.Tasks;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Loads one farm's persisted finance ledger and projects a reporting window.
    /// The store scopes the read by farm ID before the projector receives any entries.
    /// </summary>
    public sealed class SqliteFarmEconomicDashboardService
    {
        private readonly SqliteFarmFinanceStore _financeStore;
        private readonly FarmEconomicDashboardProjector _projector;

        public SqliteFarmEconomicDashboardService(SqliteDatabase database)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            _financeStore = new SqliteFarmFinanceStore(database);
            _projector = new FarmEconomicDashboardProjector();
        }

        public async Task<FarmEconomicDashboardSnapshot> GetSnapshotAsync(
            string farmId, long windowStartHour, long windowEndHour,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (windowStartHour < 0 || windowEndHour < windowStartHour)
                throw new ArgumentOutOfRangeException(nameof(windowEndHour),
                    "Dashboard window must be a valid non-negative interval.");

            var entries = await _financeStore.ReadAsync(farmId, cancellationToken)
                .ConfigureAwait(false);
            return _projector.Build(farmId, entries, windowStartHour, windowEndHour);
        }
    }
}
