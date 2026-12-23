using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqlitePrototypeEconomyTests
    {
        [Fact]
        public async Task FinanceRecordAsyncAppendsIncomeAndExpenseAndRejectsInvalidTransactions()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path, "farm-economy");
                var finance = new SqliteFarmFinanceStore(database);
                await OpenLedgerAsync(finance, "farm-economy", 10000m);

                var income = await finance.RecordAsync("farm-economy", new SimulationTime(1),
                    FinanceTransactionType.ProductionSale, 500m, "Milk lot sale", "milk-sale-001");
                Assert.Equal(10500m, income.BalanceAfter);

                var expense = await finance.RecordAsync("farm-economy", new SimulationTime(2),
                    FinanceTransactionType.Construction, 3000m, "Prototype construction", "construction-001");
                Assert.Equal(7500m, expense.BalanceAfter);
                Assert.Equal(7500m, await finance.GetBalanceAsync("farm-economy"));

                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    finance.RecordAsync("farm-economy", new SimulationTime(3),
                        FinanceTransactionType.Construction, 9000m, "Too expensive", "construction-too-expensive"));
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    finance.RecordAsync("farm-economy", new SimulationTime(1),
                        FinanceTransactionType.ProductionSale, 100m, "Backdated income", "milk-backdated"));
                await Assert.ThrowsAsync<SqliteException>(() =>
                    finance.RecordAsync("farm-economy", new SimulationTime(4),
                        FinanceTransactionType.ProductionSale, 100m, "Duplicate reference", "milk-sale-001"));

                Assert.Equal(7500m, await finance.GetBalanceAsync("farm-economy"));
                var history = await finance.ReadAsync("farm-economy");
                Assert.Equal(3, history.Count);
                Assert.Equal(FinanceTransactionType.ProductionSale, history[1].Type);
                Assert.Equal(FinanceTransactionType.Construction, history[2].Type);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task PrototypeBarnPurchaseAndCashDebitAreAtomicAndStarterIsIdempotent()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path, "farm-barn");
                var finance = new SqliteFarmFinanceStore(database);
                await OpenLedgerAsync(finance, "farm-barn", 10000m);
                var buildings = new SqlitePrototypeSceneBuildingStore(database);

                var starter = await buildings.EnsureStarterBarnAsync("farm-barn",
                    -12, 0, 8, 0, new SimulationTime(0));
                var starterAgain = await buildings.EnsureStarterBarnAsync("farm-barn",
                    -12, 0, 8, 0, new SimulationTime(0));
                Assert.Equal(starter.BuildingId, starterAgain.BuildingId);
                Assert.True(starter.IsStarter);
                Assert.Equal(10000m, await finance.GetBalanceAsync("farm-barn"));

                var purchased = await buildings.PlacePurchasedBarnAsync("farm-barn",
                    -9, 0, -4, 0, new SimulationTime(5), 5000m, "IDR", "barn-purchase-001");
                Assert.False(purchased.IsStarter);
                Assert.Equal(5000m, purchased.PurchaseCost);
                Assert.Equal(5000m, await finance.GetBalanceAsync("farm-barn"));

                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    buildings.PlacePurchasedBarnAsync("farm-barn", 0, 0, 0, 0,
                        new SimulationTime(6), 6000m, "IDR", "barn-insufficient-002"));
                await Assert.ThrowsAsync<SqliteException>(() =>
                    buildings.PlacePurchasedBarnAsync("farm-barn", 1, 0, 1, 0,
                        new SimulationTime(6), 100m, "IDR", "barn-purchase-001"));

                var all = await buildings.ReadByFarmAsync("farm-barn");
                Assert.Equal(2, all.Count);
                Assert.Equal(5000m, await finance.GetBalanceAsync("farm-barn"));
                var history = await finance.ReadAsync("farm-barn");
                Assert.Equal(2, history.Count);
                Assert.Equal(FinanceTransactionType.Construction, history[1].Type);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        private static async Task<SqliteDatabase> CreateDatabaseAsync(string path, string farmId)
        {
            string[] migrations =
            {
                "0001_core_schema.sql", "0002_farm_feed_stock.sql", "0003_farm_finance_ledger.sql",
                "0004_animal_production_records.sql", "0005_animal_health_history.sql",
                "0006_animal_genetics.sql", "0007_horse_career_results.sql", "0008_building_blueprints.sql",
                "0009_animal_ownership.sql", "0010_production_lot_inventory.sql",
                "0011_farm_building_instances.sql", "0012_farm_staff_payroll.sql",
                "0013_staff_assignments.sql", "0014_animal_feed_consumption_history.sql",
                "0015_animal_feed_disappearance_history.sql", "0016_animal_treatment_cost_history.sql",
                "0017_animal_birth_time_confidence.sql", "0018_farm_feed_ingredient_profiles.sql",
                "0019_prototype_scene_buildings.sql"
            };
            string schema = string.Join(Environment.NewLine, migrations.Select(name =>
                File.ReadAllText(Path.Combine(AppContext.BaseDirectory, name))));
            var database = new SqliteDatabase("Data Source=" + path);
            await database.InitializeAsync(schema);
            await using var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO farms (farm_id, farm_name, created_at_utc)
                VALUES ($id, $name, '2026-12-23T00:00:00Z')";
            command.Parameters.AddWithValue("$id", farmId);
            command.Parameters.AddWithValue("$name", farmId);
            await command.ExecuteNonQueryAsync();
            return database;
        }

        private static async Task OpenLedgerAsync(SqliteFarmFinanceStore finance, string farmId, decimal balance)
        {
            var ledger = new FarmFinanceLedger("IDR", balance, new SimulationTime(0));
            await finance.AppendAsync(farmId, ledger.Transactions[0]);
        }
    }
}