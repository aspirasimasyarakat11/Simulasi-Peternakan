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
    public sealed class SqliteAnimalProductionSpeciesSummaryTests
    {
        private static readonly AnimalId CattleId = new AnimalId(Guid.Parse("a1000000-0000-4000-8000-000000000001"));
        private static readonly AnimalId ChickenId = new AnimalId(Guid.Parse("a2000000-0000-4000-8000-000000000002"));

        [Fact]
        public async Task FarmProductionSummarySeparatesSpeciesAndIncompatibleUnits()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                var store = new SqliteAnimalProductionStore(database);

                await store.AppendAsync("farm-production", new AnimalProductionRecord(
                    CattleId, new SimulationTime(12), ProductionOutputType.Milk,
                    12.5, "litre", 90, "cattle-milk-001"));
                await store.AppendAsync("farm-production", new AnimalProductionRecord(
                    CattleId, new SimulationTime(24), ProductionOutputType.Milk,
                    10.0, "litre", 100, "cattle-milk-002"));
                await store.AppendAsync("farm-production", new AnimalProductionRecord(
                    ChickenId, new SimulationTime(24), ProductionOutputType.Egg,
                    80, "piece", 95, "chicken-egg-001"));

                var summary = await store.GetFarmSummaryBySpeciesAsync("farm-production");

                Assert.Equal(2, summary.Count);
                var cattle = Assert.Single(summary.Where(x => x.SpeciesCode == "cattle"));
                Assert.Equal(ProductionOutputType.Milk, cattle.OutputType);
                Assert.Equal("litre", cattle.UnitCode);
                Assert.Equal(22.5, cattle.TotalQuantity);
                Assert.Equal(2, cattle.RecordCount);
                Assert.Equal(2, cattle.DistinctLotCount);
                Assert.Equal(94.44444444444444, cattle.QuantityWeightedQuality, 8);

                var chicken = Assert.Single(summary.Where(x => x.SpeciesCode == "chicken"));
                Assert.Equal(ProductionOutputType.Egg, chicken.OutputType);
                Assert.Equal("piece", chicken.UnitCode);
                Assert.Equal(80, chicken.TotalQuantity);
                Assert.Equal(1, chicken.RecordCount);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [Fact]
        public async Task AnimalProductionHistoryCanBeReadWithinFarmBoundaryAfterTransfer()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                var store = new SqliteAnimalProductionStore(database);
                await store.AppendAsync("farm-production", new AnimalProductionRecord(
                    CattleId, new SimulationTime(10), ProductionOutputType.Milk,
                    8, "litre", 90, "before-transfer"));

                var ownership = new SqliteAnimalOwnershipStore(database);
                await ownership.TransferAsync(CattleId, "farm-production", "farm-production-buyer",
                    new SimulationTime(11), "production-history-transfer");

                await store.AppendAsync("farm-production-buyer", new AnimalProductionRecord(
                    CattleId, new SimulationTime(12), ProductionOutputType.Milk,
                    9, "litre", 95, "after-transfer"));

                var all = await store.ReadByAnimalAsync(CattleId);
                var previousFarm = await store.ReadByAnimalAndFarmAsync(CattleId, "farm-production");
                var currentFarm = await store.ReadByAnimalAndFarmAsync(CattleId, "farm-production-buyer");

                Assert.Equal(2, all.Count);
                Assert.Equal(8, Assert.Single(previousFarm).Quantity);
                Assert.Equal("before-transfer", previousFarm[0].LotId);
                Assert.Equal(9, Assert.Single(currentFarm).Quantity);
                Assert.Equal("after-transfer", currentFarm[0].LotId);
                await Assert.ThrowsAsync<ArgumentException>(() =>
                    store.ReadByAnimalAndFarmAsync(CattleId, " "));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        private static async Task<SqliteDatabase> CreateDatabaseAsync(string path)
        {
            var files = Directory.GetFiles(AppContext.BaseDirectory, "00*.sql")
                .OrderBy(file => Path.GetFileName(file), StringComparer.Ordinal).ToArray();
            Assert.Contains(files, file => Path.GetFileName(file) == "0035_treatment_current_ownership.sql");
            var database = new SqliteDatabase("Data Source=" + path);
            await database.InitializeAsync(string.Join(Environment.NewLine, files.Select(File.ReadAllText)));
            await using var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
            await connection.OpenAsync();
            await using var seed = connection.CreateCommand();
            seed.CommandText = @"INSERT INTO farms (farm_id, farm_name, created_at_utc)
                    VALUES ('farm-production', 'Production Farm', '2026-12-24T00:00:00Z'),\n                           ('farm-production-buyer', 'Buyer Farm', '2026-12-24T00:00:00Z');
                INSERT INTO breeds (breed_id, species_code, display_name)
                    VALUES ('production-cattle', 'cattle', 'Production Cattle'),
                           ('production-chicken', 'chicken', 'Production Chicken');
                INSERT INTO animals (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
                    VALUES ('a1000000-0000-4000-8000-000000000001', 'cattle', 'production-cattle', 'farm-production', 1, 0, '2026-12-24T00:00:00Z'),
                           ('a2000000-0000-4000-8000-000000000002', 'chicken', 'production-chicken', 'farm-production', 1, 0, '2026-12-24T00:00:00Z');
                INSERT INTO animal_current_ownership (animal_id, farm_id)
                    VALUES ('a1000000-0000-4000-8000-000000000001', 'farm-production'),
                           ('a2000000-0000-4000-8000-000000000002', 'farm-production')";
            await seed.ExecuteNonQueryAsync();
            return database;
        }
    }
}
