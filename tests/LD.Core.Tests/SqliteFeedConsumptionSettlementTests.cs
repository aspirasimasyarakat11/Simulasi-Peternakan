using System;
using System.IO;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqliteFeedConsumptionSettlementTests
    {
        [Fact]
        public async Task FeedingAtomicallyDeductsStockDebitsCashAndPersistsHistory()
        {
            string path = Path.GetTempFileName();
            try
            {
                string migrations = string.Join(Environment.NewLine, new[]
                {
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0001_core_schema.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0002_farm_feed_stock.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0003_farm_finance_ledger.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0004_animal_production_records.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0005_animal_health_history.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0006_animal_genetics.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0007_horse_career_results.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0008_building_blueprints.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0009_animal_ownership.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0014_animal_feed_consumption_history.sql"))
                });
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(migrations);

                await using (var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True"))
                {
                    await connection.OpenAsync();
                    await using var seed = connection.CreateCommand();
                    seed.CommandText = @"INSERT INTO farms (farm_id, farm_name, created_at_utc)
                        VALUES ('farm-atomic', 'Atomic Farm', '2026-12-23T00:00:00Z');
                        INSERT INTO breeds (breed_id, species_code, display_name)
                        VALUES ('bali-atomic', 'cattle', 'Bali Atomic');
                        INSERT INTO animals (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
                        VALUES ('animal-atomic', 'cattle', 'bali-atomic', 'farm-atomic', 1, 0, '2026-12-23T00:00:00Z');
                        INSERT INTO animal_current_ownership (animal_id, farm_id)
                        VALUES ('animal-atomic', 'farm-atomic');";
                    await seed.ExecuteNonQueryAsync();
                }

                var finance = new SqliteFarmFinanceStore(database);
                var opening = new FarmFinanceLedger("IDR", 10000m, new SimulationTime(0));
                await finance.AppendAsync("farm-atomic", opening.Transactions[0]);
                var inventory = new SqliteFeedInventoryStore(database);
                await inventory.ReceiveAsync("farm-atomic", "hay", 10);
                var ingredient = new FeedIngredient("hay", 0.9, 8, 100, 300, 5, 2, 100m);
                var settlementStore = new SqliteFeedConsumptionSettlementStore(database);

                var result = await settlementStore.RecordFeedingAsync(
                    "farm-atomic", "animal-atomic", new SimulationTime(12),
                    new[] { new RationLine(ingredient, 2) }, "IDR", "feed-atomic-001",
                    DateTimeOffset.UtcNow);

                Assert.Equal(2, result.TotalQuantityKgAsFed, 6);
                Assert.Equal(200m, result.TotalCost);
                Assert.Equal(9800m, result.FarmBalanceAfter);
                Assert.Equal(8, await inventory.GetAvailableAsync("farm-atomic", "hay"), 6);
                Assert.Equal(9800m, await finance.GetBalanceAsync("farm-atomic"));
                var history = await new SqliteAnimalFeedConsumptionStore(database)
                    .ReadByAnimalAsync("animal-atomic");
                Assert.Single(history);
                Assert.Equal(result.FeedingEventId, history[0].EventId);
                Assert.Equal(200m, history[0].TotalCost);
                var financeHistory = await finance.ReadAsync("farm-atomic");
                Assert.Equal(FinanceTransactionType.FeedPurchase, financeHistory[1].Type);
                Assert.Equal("feed-atomic-001", financeHistory[1].ReferenceCode);

                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    settlementStore.RecordFeedingAsync("farm-atomic", "animal-atomic",
                        new SimulationTime(11), new[] { new RationLine(ingredient, 1) },
                        "IDR", "feed-atomic-backdated", DateTimeOffset.UtcNow));
                Assert.Equal(8, await inventory.GetAvailableAsync("farm-atomic", "hay"), 6);
                Assert.Equal(9800m, await finance.GetBalanceAsync("farm-atomic"));

                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    settlementStore.RecordFeedingAsync("farm-atomic", "animal-atomic",
                        new SimulationTime(13), new[] { new RationLine(ingredient, 9) },
                        "IDR", "feed-atomic-insufficient-stock", DateTimeOffset.UtcNow));
                Assert.Equal(8, await inventory.GetAvailableAsync("farm-atomic", "hay"), 6);
                Assert.Equal(9800m, await finance.GetBalanceAsync("farm-atomic"));
                Assert.Single(await new SqliteAnimalFeedConsumptionStore(database)
                    .ReadByAnimalAsync("animal-atomic"));

                await Assert.ThrowsAsync<SqliteException>(() =>
                    settlementStore.RecordFeedingAsync("farm-atomic", "animal-atomic",
                        new SimulationTime(14), new[] { new RationLine(ingredient, 1) },
                        "IDR", "feed-atomic-001", DateTimeOffset.UtcNow));
                Assert.Equal(8, await inventory.GetAvailableAsync("farm-atomic", "hay"), 6);
                Assert.Equal(9800m, await finance.GetBalanceAsync("farm-atomic"));
                Assert.Single(await new SqliteAnimalFeedConsumptionStore(database)
                    .ReadByAnimalAsync("animal-atomic"));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task FailedLaterIngredientDoesNotPartiallyConsumeEarlierIngredient()
        {
            string path = Path.GetTempFileName();
            try
            {
                string migrations = string.Join(Environment.NewLine, new[]
                {
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0001_core_schema.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0002_farm_feed_stock.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0003_farm_finance_ledger.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0004_animal_production_records.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0005_animal_health_history.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0006_animal_genetics.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0007_horse_career_results.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0008_building_blueprints.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0009_animal_ownership.sql")),
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0014_animal_feed_consumption_history.sql"))
                });
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(migrations);
                await using (var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True"))
                {
                    await connection.OpenAsync();
                    await using var seed = connection.CreateCommand();
                    seed.CommandText = @"INSERT INTO farms (farm_id, farm_name, created_at_utc)
                        VALUES ('farm-rollback', 'Rollback Farm', '2026-12-23T00:00:00Z');
                        INSERT INTO breeds (breed_id, species_code, display_name)
                        VALUES ('bali-rollback', 'cattle', 'Bali Rollback');
                        INSERT INTO animals (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
                        VALUES ('animal-rollback', 'cattle', 'bali-rollback', 'farm-rollback', 1, 0, '2026-12-23T00:00:00Z');
                        INSERT INTO animal_current_ownership (animal_id, farm_id)
                        VALUES ('animal-rollback', 'farm-rollback');";
                    await seed.ExecuteNonQueryAsync();
                }

                var finance = new SqliteFarmFinanceStore(database);
                var opening = new FarmFinanceLedger("IDR", 5000m, new SimulationTime(0));
                await finance.AppendAsync("farm-rollback", opening.Transactions[0]);
                var inventory = new SqliteFeedInventoryStore(database);
                await inventory.ReceiveAsync("farm-rollback", "alfalfa", 5);
                await inventory.ReceiveAsync("farm-rollback", "corn", 0.5);
                var alfalfa = new FeedIngredient("alfalfa", 0.9, 8, 100, 300, 5, 2, 10m);
                var corn = new FeedIngredient("corn", 0.88, 13, 90, 20, 1, 3, 20m);
                var settlementStore = new SqliteFeedConsumptionSettlementStore(database);

                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    settlementStore.RecordFeedingAsync("farm-rollback", "animal-rollback",
                        new SimulationTime(1),
                        new[] { new RationLine(alfalfa, 1), new RationLine(corn, 1) },
                        "IDR", "feed-rollback-001", DateTimeOffset.UtcNow));

                Assert.Equal(5, await inventory.GetAvailableAsync("farm-rollback", "alfalfa"), 6);
                Assert.Equal(0.5, await inventory.GetAvailableAsync("farm-rollback", "corn"), 6);
                Assert.Equal(5000m, await finance.GetBalanceAsync("farm-rollback"));
                Assert.Empty(await new SqliteAnimalFeedConsumptionStore(database)
                    .ReadByAnimalAsync("animal-rollback"));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}