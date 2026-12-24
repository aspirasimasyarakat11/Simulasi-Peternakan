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
    public sealed class SqliteAnimalTradeStoreTests
    {
        [Fact]
        public async Task PurchaseAtomicallyTransfersOwnershipAndSettlesBothFarmLedgers()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path, "farm-seller", "farm-buyer");
                var finance = new SqliteFarmFinanceStore(database);
                await OpenLedgerAsync(finance, "farm-seller", 1000m);
                await OpenLedgerAsync(finance, "farm-buyer", 5000m);
                AnimalId animalId = await SeedAnimalAsync(path, "farm-seller");
                var trades = new SqliteAnimalTradeSettlementStore(database);

                var result = await trades.SettleSaleAsync(animalId, "farm-seller", "farm-buyer",
                    new SimulationTime(5), 1250m, "IDR", "trade-success-001");

                Assert.Equal(animalId, result.AnimalId);
                Assert.Equal(1250m, result.SalePrice);
                Assert.Equal(3750m, result.BuyerBalanceAfter);
                Assert.Equal(2250m, result.SellerBalanceAfter);
                Assert.Equal("farm-buyer", await new SqliteAnimalOwnershipStore(database).GetCurrentOwnerAsync(animalId));
                Assert.Equal(3750m, await finance.GetBalanceAsync("farm-buyer"));
                Assert.Equal(2250m, await finance.GetBalanceAsync("farm-seller"));

                var buyerLedger = await finance.ReadAsync("farm-buyer");
                var sellerLedger = await finance.ReadAsync("farm-seller");
                Assert.Equal(FinanceTransactionType.AnimalPurchase, buyerLedger[1].Type);
                Assert.Equal(FinanceTransactionType.AnimalSale, sellerLedger[1].Type);
                Assert.Equal("trade-success-001", buyerLedger[1].ReferenceCode);
                Assert.Equal("trade-success-001", sellerLedger[1].ReferenceCode);
                var history = await new SqliteAnimalOwnershipStore(database).ReadHistoryAsync(animalId);
                Assert.Single(history);
                Assert.Equal("farm-seller", history[0].PreviousOwnerFarmId);
                Assert.Equal("farm-buyer", history[0].NewOwnerFarmId);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task AcquisitionCostIsResolvedFromLatestIncomingPurchaseReference()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path, "farm-origin", "farm-current", "farm-next");
                var finance = new SqliteFarmFinanceStore(database);
                await OpenLedgerAsync(finance, "farm-origin", 1000m);
                await OpenLedgerAsync(finance, "farm-current", 5000m);
                await OpenLedgerAsync(finance, "farm-next", 5000m);
                AnimalId animalId = await SeedAnimalAsync(path, "farm-origin");
                var trades = new SqliteAnimalTradeSettlementStore(database);

                await trades.SettleSaleAsync(animalId, "farm-origin", "farm-current",
                    new SimulationTime(5), 1250m, "IDR", "acquisition-first-001");
                var acquisitionCosts = new SqliteAnimalAcquisitionCostStore(database);
                Assert.Equal(1250m, await acquisitionCosts.GetRecordedAcquisitionCostAsync(
                    animalId, "farm-current", 5, "IDR"));

                var secondSale = await trades.SettleSaleAsync(animalId, "farm-current", "farm-next",
                    new SimulationTime(5), 2100m, "IDR", "acquisition-second-002");
                Assert.Equal(2100m, await acquisitionCosts.GetRecordedAcquisitionCostAsync(
                    animalId, "farm-next", 5, "IDR"));
                var report = await new SqliteAnimalRealizedProfitabilityHistoryService(database)
                    .GetReportAsync(secondSale);
                Assert.Equal(5L, report.OwnershipStartHour);
                Assert.Equal(1250m, report.AcquisitionCost);
                Assert.Equal(850m, report.NetRealizedMarginBeforeSharedCosts);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task InsufficientBuyerFundsRollBackOwnershipAndBothLedgers()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path, "farm-seller", "farm-buyer");
                var finance = new SqliteFarmFinanceStore(database);
                await OpenLedgerAsync(finance, "farm-seller", 1000m);
                await OpenLedgerAsync(finance, "farm-buyer", 500m);
                AnimalId animalId = await SeedAnimalAsync(path, "farm-seller");
                var trades = new SqliteAnimalTradeSettlementStore(database);

                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    trades.SettleSaleAsync(animalId, "farm-seller", "farm-buyer",
                        new SimulationTime(5), 750m, "IDR", "trade-insufficient-001"));

                Assert.Equal("farm-seller", await new SqliteAnimalOwnershipStore(database).GetCurrentOwnerAsync(animalId));
                Assert.Equal(1000m, await finance.GetBalanceAsync("farm-seller"));
                Assert.Equal(500m, await finance.GetBalanceAsync("farm-buyer"));
                Assert.Empty(await new SqliteAnimalOwnershipStore(database).ReadHistoryAsync(animalId));
                Assert.Single(await finance.ReadAsync("farm-seller"));
                Assert.Single(await finance.ReadAsync("farm-buyer"));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task DuplicateSellerFinanceReferenceRollsBackBuyerDebitAndOwnership()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path, "farm-seller", "farm-buyer");
                var finance = new SqliteFarmFinanceStore(database);
                await OpenLedgerAsync(finance, "farm-seller", 1000m);
                await OpenLedgerAsync(finance, "farm-buyer", 5000m);
                var sellerLedger = new FarmFinanceLedger("IDR", 1000m, new SimulationTime(0));
                var priorIncome = sellerLedger.Receive(new SimulationTime(2),
                    FinanceTransactionType.OtherIncome, 100m, "Existing income", "trade-collision-001");
                await finance.AppendAsync("farm-seller", priorIncome);
                AnimalId animalId = await SeedAnimalAsync(path, "farm-seller");

                await Assert.ThrowsAsync<SqliteException>(() =>
                    new SqliteAnimalTradeSettlementStore(database).SettleSaleAsync(
                        animalId, "farm-seller", "farm-buyer", new SimulationTime(5),
                        500m, "IDR", "trade-collision-001"));

                Assert.Equal("farm-seller", await new SqliteAnimalOwnershipStore(database).GetCurrentOwnerAsync(animalId));
                Assert.Equal(5000m, await finance.GetBalanceAsync("farm-buyer"));
                Assert.Equal(1100m, await finance.GetBalanceAsync("farm-seller"));
                Assert.Empty(await new SqliteAnimalOwnershipStore(database).ReadHistoryAsync(animalId));
                Assert.Single(await finance.ReadAsync("farm-buyer"));
                Assert.Equal(2, (await finance.ReadAsync("farm-seller")).Count);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task AFormerOwnerCannotSellTheAnimalAgain()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path, "farm-seller", "farm-buyer");
                var finance = new SqliteFarmFinanceStore(database);
                await OpenLedgerAsync(finance, "farm-seller", 1000m);
                await OpenLedgerAsync(finance, "farm-buyer", 5000m);
                AnimalId animalId = await SeedAnimalAsync(path, "farm-seller");
                var trades = new SqliteAnimalTradeSettlementStore(database);

                await trades.SettleSaleAsync(animalId, "farm-seller", "farm-buyer",
                    new SimulationTime(5), 100m, "IDR", "trade-first-001");

                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    trades.SettleSaleAsync(animalId, "farm-seller", "farm-buyer",
                        new SimulationTime(6), 100m, "IDR", "trade-stale-owner-002"));

                Assert.Equal("farm-buyer", await new SqliteAnimalOwnershipStore(database).GetCurrentOwnerAsync(animalId));
                Assert.Equal(4900m, await finance.GetBalanceAsync("farm-buyer"));
                Assert.Equal(1100m, await finance.GetBalanceAsync("farm-seller"));
                Assert.Single(await new SqliteAnimalOwnershipStore(database).ReadHistoryAsync(animalId));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task FarmTradeHistoryIncludesBothPurchasesAndSalesButSellerHistoryRemainsSellerOnly()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path, "farm-origin", "farm-middle", "farm-final");
                var finance = new SqliteFarmFinanceStore(database);
                await OpenLedgerAsync(finance, "farm-origin", 1000m);
                await OpenLedgerAsync(finance, "farm-middle", 5000m);
                await OpenLedgerAsync(finance, "farm-final", 5000m);
                AnimalId animalId = await SeedAnimalAsync(path, "farm-origin");
                var trades = new SqliteAnimalTradeSettlementStore(database);
                await trades.SettleSaleAsync(animalId, "farm-origin", "farm-middle",
                    new SimulationTime(5), 500m, "IDR", "trade-origin-middle");
                await trades.SettleSaleAsync(animalId, "farm-middle", "farm-final",
                    new SimulationTime(10), 750m, "IDR", "trade-middle-final");

                var history = new SqliteAnimalSaleHistoryStore(database);
                var middleFarmTrades = await history.ReadSalesInvolvingFarmAsync("farm-middle", 0, 20);
                var middleFarmSales = await history.ReadSellerSalesAsync("farm-middle", 0, 20);
                var finalFarmTrades = await history.ReadSalesInvolvingFarmAsync("farm-final", 0, 20);
                var originFarmTrades = await history.ReadSalesInvolvingFarmAsync("farm-origin", 0, 4);

                Assert.Equal(2, middleFarmTrades.Count);
                Assert.Equal(new[] { "trade-origin-middle", "trade-middle-final" },
                    middleFarmTrades.Select(item => item.ReferenceCode).ToArray());
                Assert.Single(middleFarmSales);
                Assert.Equal("trade-middle-final", middleFarmSales[0].ReferenceCode);
                Assert.Single(finalFarmTrades);
                Assert.Equal("trade-middle-final", finalFarmTrades[0].ReferenceCode);
                Assert.Empty(originFarmTrades);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        private static async Task<SqliteDatabase> CreateDatabaseAsync(string path, params string[] farms)
        {
            string[] migrations =
            {
                "0001_core_schema.sql", "0002_farm_feed_stock.sql", "0003_farm_finance_ledger.sql",
                "0004_animal_production_records.sql", "0005_animal_health_history.sql",
                "0006_animal_genetics.sql", "0007_horse_career_results.sql", "0008_building_blueprints.sql",
                "0009_animal_ownership.sql", "0010_production_lot_inventory.sql",
                "0011_farm_building_instances.sql", "0012_farm_staff_payroll.sql",
                "0013_staff_assignments.sql", "0014_animal_feed_consumption_history.sql",
                "0015_animal_feed_disappearance_history.sql", "0016_animal_treatment_cost_history.sql"
            };
            string schema = string.Join(Environment.NewLine, migrations.Select(name =>
                File.ReadAllText(Path.Combine(AppContext.BaseDirectory, name))));
            var database = new SqliteDatabase("Data Source=" + path);
            await database.InitializeAsync(schema);
            await using var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
            await connection.OpenAsync();
            foreach (string farm in farms)
            {
                await using var command = connection.CreateCommand();
                command.CommandText = @"INSERT INTO farms (farm_id, farm_name, created_at_utc)
                    VALUES ($id, $name, '2026-12-23T00:00:00Z')";
                command.Parameters.AddWithValue("$id", farm);
                command.Parameters.AddWithValue("$name", farm);
                await command.ExecuteNonQueryAsync();
            }
            return database;
        }

        private static async Task OpenLedgerAsync(SqliteFarmFinanceStore finance, string farmId, decimal balance)
        {
            var ledger = new FarmFinanceLedger("IDR", balance, new SimulationTime(0));
            await finance.AppendAsync(farmId, ledger.Transactions[0]);
        }

        private static async Task<AnimalId> SeedAnimalAsync(string path, string farmId)
        {
            AnimalId id = AnimalId.NewId();
            await using var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO breeds (breed_id, species_code, display_name)
                    VALUES ('trade-bali', 'cattle', 'Bali Trade Test');
                INSERT INTO animals (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
                    VALUES ($animal, 'cattle', 'trade-bali', $farm, 1, 0, '2026-12-23T00:00:00Z');
                INSERT INTO animal_current_ownership (animal_id, farm_id)
                    VALUES ($animal, $farm)";
            command.Parameters.AddWithValue("$animal", id.ToString());
            command.Parameters.AddWithValue("$farm", farmId);
            await command.ExecuteNonQueryAsync();
            return id;
        }

    }
}
