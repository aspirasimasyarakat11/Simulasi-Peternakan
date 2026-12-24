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
    public sealed class SqliteSpeciesProductionSalesStoreTests
    {
        private static readonly AnimalId CattleId =
            new AnimalId(Guid.Parse("c1000000-0000-4000-8000-000000000001"));
        private static readonly AnimalId ChickenId =
            new AnimalId(Guid.Parse("c2000000-0000-4000-8000-000000000002"));

        [Fact]
        public async Task ReportsOnlyRealizedSalesAndKeepsSpeciesAndUnitsSeparate()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                var finance = new SqliteFarmFinanceStore(database);
                var opening = new FarmFinanceLedger("IDR", 100000m, new SimulationTime(0));
                await finance.AppendAsync("farm-sales", opening.Transactions[0]);

                var production = new SqliteAnimalProductionStore(database);
                await production.AppendAsync("farm-sales", new AnimalProductionRecord(
                    CattleId, new SimulationTime(2), ProductionOutputType.Milk,
                    10, "litre", 95, "cattle-milk"));
                await production.AppendAsync("farm-sales", new AnimalProductionRecord(
                    ChickenId, new SimulationTime(2), ProductionOutputType.Egg,
                    20, "piece", 90, "chicken-eggs"));

                var inventory = new SqliteProductionInventoryStore(database);
                await inventory.SellLotAsync("farm-sales", "cattle-milk", 2m, 1000m,
                    "IDR", new SimulationTime(4), "cattle-sale-001");
                await inventory.SellLotAsync("farm-sales", "cattle-milk", 1m, 1500m,
                    "IDR", new SimulationTime(6), "cattle-sale-002");
                await inventory.SellLotAsync("farm-sales", "chicken-eggs", 5m, 500m,
                    "IDR", new SimulationTime(7), "chicken-sale-001");

                var store = new SqliteSpeciesProductionSalesStore(database);
                var allSales = await store.GetFarmSummaryAsync("farm-sales", 0, 8);

                Assert.Equal(2, allSales.Count);
                var cattle = Assert.Single(allSales.Where(x => x.SpeciesCode == "cattle"));
                Assert.Equal(ProductionOutputType.Milk, cattle.OutputType);
                Assert.Equal("litre", cattle.UnitCode);
                Assert.Equal("IDR", cattle.CurrencyCode);
                Assert.Equal(3d, cattle.QuantitySold);
                Assert.Equal(3500m, cattle.RealizedRevenue);
                Assert.Equal(2, cattle.SaleCount);
                Assert.Equal(1, cattle.DistinctLotCount);
                Assert.Equal(4, cattle.FirstSaleHour);
                Assert.Equal(6, cattle.LastSaleHour);

                var chicken = Assert.Single(allSales.Where(x => x.SpeciesCode == "chicken"));
                Assert.Equal(ProductionOutputType.Egg, chicken.OutputType);
                Assert.Equal("piece", chicken.UnitCode);
                Assert.Equal(5d, chicken.QuantitySold);
                Assert.Equal(2500m, chicken.RealizedRevenue);
                Assert.Equal(1, chicken.SaleCount);

                var earlyWindow = await store.GetFarmSummaryAsync("farm-sales", 4, 5);
                var earlyCattle = Assert.Single(earlyWindow);
                Assert.Equal("cattle", earlyCattle.SpeciesCode);
                Assert.Equal(2d, earlyCattle.QuantitySold);
                Assert.Equal(2000m, earlyCattle.RealizedRevenue);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        private static async Task<SqliteDatabase> CreateDatabaseAsync(string path)
        {
            var files = Directory.GetFiles(AppContext.BaseDirectory, "00*.sql")
                .OrderBy(file => Path.GetFileName(file), StringComparer.Ordinal).ToArray();
            Assert.Contains(files, file =>
                Path.GetFileName(file) == "0036_production_lot_species_provenance.sql");

            var database = new SqliteDatabase("Data Source=" + path);
            await database.InitializeAsync(string.Join(Environment.NewLine, files.Select(File.ReadAllText)));

            await using var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
            await connection.OpenAsync();
            await using var seed = connection.CreateCommand();
            seed.CommandText = @"
                INSERT INTO farms (farm_id, farm_name, created_at_utc)
                    VALUES ('farm-sales', 'Sales Farm', '2026-12-24T00:00:00Z');
                INSERT INTO breeds (breed_id, species_code, display_name)
                    VALUES ('sales-cattle', 'cattle', 'Sales Cattle'),
                           ('sales-chicken', 'chicken', 'Sales Chicken');
                INSERT INTO animals (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
                    VALUES ('c1000000-0000-4000-8000-000000000001', 'cattle', 'sales-cattle', 'farm-sales', 1, 0, '2026-12-24T00:00:00Z'),
                           ('c2000000-0000-4000-8000-000000000002', 'chicken', 'sales-chicken', 'farm-sales', 1, 0, '2026-12-24T00:00:00Z');
                INSERT INTO animal_current_ownership (animal_id, farm_id)
                    VALUES ('c1000000-0000-4000-8000-000000000001', 'farm-sales'),
                           ('c2000000-0000-4000-8000-000000000002', 'farm-sales')";
            await seed.ExecuteNonQueryAsync();
            return database;
        }
    }
}