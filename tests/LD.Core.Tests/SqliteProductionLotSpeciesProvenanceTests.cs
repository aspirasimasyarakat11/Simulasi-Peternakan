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
    public sealed class SqliteProductionLotSpeciesProvenanceTests
    {
        private static readonly AnimalId CattleId = new AnimalId(Guid.Parse("b1000000-0000-4000-8000-000000000001"));
        private static readonly AnimalId GoatId = new AnimalId(Guid.Parse("b2000000-0000-4000-8000-000000000002"));

        [Fact]
        public async Task MigrationBackfillsUnambiguousLotsAndKeepsMixedLegacyLotsUnassigned()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseBeforeSpeciesMigrationAsync(path);
                var store = new SqliteAnimalProductionStore(database);

                await store.AppendAsync("farm-lot-provenance", Milk(CattleId, "legacy-cattle", 12));
                await store.AppendAsync("farm-lot-provenance", Milk(GoatId, "legacy-goat", 8));
                await store.AppendAsync("farm-lot-provenance", Milk(CattleId, "legacy-mixed", 5));
                await store.AppendAsync("farm-lot-provenance", Milk(GoatId, "legacy-mixed", 4));

                await ApplySpeciesMigrationAsync(path);

                Assert.Equal("cattle", await ReadLotSpeciesAsync(path, "legacy-cattle"));
                Assert.Equal("goat", await ReadLotSpeciesAsync(path, "legacy-goat"));
                Assert.Null(await ReadLotSpeciesAsync(path, "legacy-mixed"));

                var inventory = new SqliteProductionInventoryStore(database);
                Assert.Equal("cattle", (await inventory.GetLotAsync("farm-lot-provenance", "legacy-cattle")).SpeciesCode);
                Assert.Equal("goat", (await inventory.GetLotAsync("farm-lot-provenance", "legacy-goat")).SpeciesCode);
                Assert.Null((await inventory.GetLotAsync("farm-lot-provenance", "legacy-mixed")).SpeciesCode);
                var farmLots = await inventory.GetLotsByFarmAsync("farm-lot-provenance");
                Assert.Equal("cattle", Assert.Single(farmLots, x => x.LotId == "legacy-cattle").SpeciesCode);
                Assert.Null(Assert.Single(farmLots, x => x.LotId == "legacy-mixed").SpeciesCode);

                // Same-species additions remain valid after migration.
                await store.AppendAsync("farm-lot-provenance", Milk(CattleId, "legacy-cattle", 2));

                // A lot can no longer silently combine cattle and goat milk.
                await Assert.ThrowsAsync<SqliteException>(() =>
                    store.AppendAsync("farm-lot-provenance", Milk(GoatId, "legacy-cattle", 1)));

                // Historical mixed lots stay explicitly unresolved; new records cannot
                // make their attribution look certain after the fact.
                await Assert.ThrowsAsync<SqliteException>(() =>
                    store.AppendAsync("farm-lot-provenance", Milk(CattleId, "legacy-mixed", 1)));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task RealizedProductionSalesAreGroupedBySpeciesAndReportingWindow()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseBeforeSpeciesMigrationAsync(path);
                var production = new SqliteAnimalProductionStore(database);
                await production.AppendAsync("farm-lot-provenance", Milk(CattleId, "sale-cattle", 12));
                await production.AppendAsync("farm-lot-provenance", Milk(GoatId, "sale-goat", 8));
                await ApplySpeciesMigrationAsync(path);

                var finance = new SqliteFarmFinanceStore(database);
                var opening = new FarmFinanceLedger("IDR", 10000m, new SimulationTime(0));
                await finance.AppendAsync("farm-lot-provenance", opening.Transactions[0]);

                var inventory = new SqliteProductionInventoryStore(database);
                await inventory.SellLotAsync("farm-lot-provenance", "sale-cattle",
                    4m, 100m, "IDR", new SimulationTime(1), "cattle-milk-sale-001");
                await inventory.SellLotAsync("farm-lot-provenance", "sale-goat",
                    2m, 80m, "IDR", new SimulationTime(2), "goat-milk-sale-001");

                var report = new SqliteSpeciesProductionSalesService(database);
                var firstWindow = await report.ReadAsync("farm-lot-provenance", 0, 1);
                var allSales = await report.ReadAsync("farm-lot-provenance", 0, 2);

                var cattle = Assert.Single(firstWindow);
                Assert.Equal("cattle", cattle.SpeciesCode);
                Assert.Equal(4m, cattle.QuantitySold);
                Assert.Equal(400m, cattle.RealizedRevenue);
                Assert.Equal(1, cattle.SaleCount);

                Assert.Equal(2, allSales.Count);
                Assert.Contains(allSales, x => x.SpeciesCode == "goat" &&
                    x.QuantitySold == 2m && x.RealizedRevenue == 160m);
                Assert.Contains(allSales, x => x.SpeciesCode == "cattle" &&
                    x.QuantitySold == 4m && x.RealizedRevenue == 400m);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        private static AnimalProductionRecord Milk(AnimalId animalId, string lotId, double quantity) =>
            new AnimalProductionRecord(animalId, new SimulationTime(12),
                ProductionOutputType.Milk, quantity, "litre", 90, lotId);

        private static async Task<SqliteDatabase> CreateDatabaseBeforeSpeciesMigrationAsync(string path)
        {
            var files = Directory.GetFiles(AppContext.BaseDirectory, "00*.sql")
                .Where(file => Path.GetFileName(file) != "0036_production_lot_species_provenance.sql")
                .OrderBy(file => Path.GetFileName(file), StringComparer.Ordinal).ToArray();
            var database = new SqliteDatabase("Data Source=" + path);
            await database.InitializeAsync(string.Join(Environment.NewLine, files.Select(File.ReadAllText)));

            await using var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
            await connection.OpenAsync();
            await using var seed = connection.CreateCommand();
            seed.CommandText = @"INSERT INTO farms (farm_id, farm_name, created_at_utc)
                    VALUES ('farm-lot-provenance', 'Lot Provenance Farm', '2026-12-24T00:00:00Z');
                INSERT INTO breeds (breed_id, species_code, display_name)
                    VALUES ('lot-cattle', 'cattle', 'Lot Cattle'),
                           ('lot-goat', 'goat', 'Lot Goat');
                INSERT INTO animals (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
                    VALUES ('b1000000-0000-4000-8000-000000000001', 'cattle', 'lot-cattle', 'farm-lot-provenance', 1, 0, '2026-12-24T00:00:00Z'),
                           ('b2000000-0000-4000-8000-000000000002', 'goat', 'lot-goat', 'farm-lot-provenance', 1, 0, '2026-12-24T00:00:00Z');
                INSERT INTO animal_current_ownership (animal_id, farm_id)
                    VALUES ('b1000000-0000-4000-8000-000000000001', 'farm-lot-provenance'),
                           ('b2000000-0000-4000-8000-000000000002', 'farm-lot-provenance')";
            await seed.ExecuteNonQueryAsync();
            return database;
        }

        private static async Task ApplySpeciesMigrationAsync(string path)
        {
            string migrationPath = Path.Combine(AppContext.BaseDirectory,
                "0036_production_lot_species_provenance.sql");
            string sql = await File.ReadAllTextAsync(migrationPath);
            await using var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
        }

        private static async Task<string> ReadLotSpeciesAsync(string path, string lotId)
        {
            await using var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT species_code FROM farm_production_lots
                WHERE farm_id = 'farm-lot-provenance' AND lot_id = $lot";
            command.Parameters.AddWithValue("$lot", lotId);
            var value = await command.ExecuteScalarAsync();
            return value == null || value == DBNull.Value ? null : Convert.ToString(value);
        }
    }
}
