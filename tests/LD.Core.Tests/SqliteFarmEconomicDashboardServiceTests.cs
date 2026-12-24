using System;
using System.IO;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqliteFarmEconomicDashboardServiceTests
    {
        [Fact]
        public async Task SnapshotUsesOnlySelectedFarmsPersistedLedgerAndCountsSaleOnce()
        {
            string path = Path.GetTempFileName();
            try
            {
                string coreSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0001_core_schema.sql"));
                string financeSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0003_farm_finance_ledger.sql"));
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(coreSchema + Environment.NewLine + financeSchema);

                var farms = new SqliteFarmStore(database);
                await farms.EnsureExistsAsync("farm-dairy", "Dairy Farm", DateTimeOffset.UnixEpoch);
                await farms.EnsureExistsAsync("farm-poultry", "Poultry Farm", DateTimeOffset.UnixEpoch);

                var finance = new SqliteFarmFinanceStore(database);
                var dairyOpening = new FarmFinanceLedger("IDR", 1000000m, new SimulationTime(0));
                var poultryOpening = new FarmFinanceLedger("IDR", 250000m, new SimulationTime(0));
                await finance.AppendAsync("farm-dairy", dairyOpening.Transactions[0]);
                await finance.AppendAsync("farm-poultry", poultryOpening.Transactions[0]);

                // A realized production sale is represented by one persisted finance entry.
                await finance.RecordAsync("farm-dairy", new SimulationTime(4),
                    FinanceTransactionType.ProductionSale, 175000m,
                    "Measured milk lot sale", "milk-lot-sale-001");

                var dashboards = new SqliteFarmEconomicDashboardService(database);
                var dairy = await dashboards.GetSnapshotAsync("farm-dairy", 0, 8);
                var poultry = await dashboards.GetSnapshotAsync("farm-poultry", 0, 8);

                Assert.Equal(1000000m, dairy.OpeningCashBalance);
                Assert.Equal(1175000m, dairy.ClosingCashBalance);
                Assert.Equal(175000m, dairy.Income);
                Assert.Equal(0m, dairy.Expenses);
                Assert.Equal(175000m, dairy.NetCashFlow);
                Assert.Equal(175000m, dairy.OperatingIncome);
                Assert.Equal(1, dairy.TransactionCount);
                Assert.Equal(175000m, dairy.IncomeByType[FinanceTransactionType.ProductionSale]);

                Assert.Equal(250000m, poultry.OpeningCashBalance);
                Assert.Equal(250000m, poultry.ClosingCashBalance);
                Assert.Equal(0m, poultry.Income);
                Assert.Equal(0, poultry.TransactionCount);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task EmptyReportingWindowKeepsPersistedCashBalanceWithoutInventingIncome()
        {
            string path = Path.GetTempFileName();
            try
            {
                string coreSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0001_core_schema.sql"));
                string financeSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0003_farm_finance_ledger.sql"));
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(coreSchema + Environment.NewLine + financeSchema);
                await new SqliteFarmStore(database).EnsureExistsAsync(
                    "farm-quiet", "Quiet Farm", DateTimeOffset.UnixEpoch);

                var finance = new SqliteFarmFinanceStore(database);
                var opening = new FarmFinanceLedger("IDR", 900m, new SimulationTime(0));
                await finance.AppendAsync("farm-quiet", opening.Transactions[0]);
                await finance.RecordAsync("farm-quiet", new SimulationTime(2),
                    FinanceTransactionType.OtherIncome, 100m, "Recorded income", "income-001");

                var snapshot = await new SqliteFarmEconomicDashboardService(database)
                    .GetSnapshotAsync("farm-quiet", 5, 8);

                Assert.Equal(1000m, snapshot.OpeningCashBalance);
                Assert.Equal(1000m, snapshot.ClosingCashBalance);
                Assert.Equal(0m, snapshot.Income);
                Assert.Equal(0m, snapshot.NetCashFlow);
                Assert.Equal(0, snapshot.TransactionCount);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
