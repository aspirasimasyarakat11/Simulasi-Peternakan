using System;
using System.Threading;
using System.Threading.Tasks;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Builds daily and weekly financial reports from the persisted farm ledger.
    /// All boundaries are derived from absolute in-game hours, never system time.
    /// </summary>
    public sealed class SqliteFarmPeriodReportService
    {
        private readonly SqliteFarmEconomicDashboardService _dashboard;

        public SqliteFarmPeriodReportService(SqliteDatabase database)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            _dashboard = new SqliteFarmEconomicDashboardService(database);
        }

        public async Task<FarmPeriodFinancialReport> GetDailyReportAsync(
            string farmId, long currentSimulationHour,
            CancellationToken cancellationToken = default)
        {
            var period = FarmReportingPeriod.ForDay(currentSimulationHour);
            var snapshot = await _dashboard.GetSnapshotAsync(farmId,
                period.StartHour, period.EndHour, cancellationToken).ConfigureAwait(false);
            return new FarmPeriodFinancialReport(period, snapshot);
        }

        public async Task<FarmPeriodFinancialReport> GetWeeklyReportAsync(
            string farmId, long currentSimulationHour,
            CancellationToken cancellationToken = default)
        {
            var period = FarmReportingPeriod.ForWeek(currentSimulationHour);
            var snapshot = await _dashboard.GetSnapshotAsync(farmId,
                period.StartHour, period.EndHour, cancellationToken).ConfigureAwait(false);
            return new FarmPeriodFinancialReport(period, snapshot);
        }
    }
}