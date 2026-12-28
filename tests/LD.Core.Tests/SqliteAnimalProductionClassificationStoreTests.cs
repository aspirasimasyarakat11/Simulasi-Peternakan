using System;
using System.IO;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqliteAnimalProductionClassificationStoreTests
    {
        private static readonly AnimalId TestAnimalId =
            new AnimalId(Guid.Parse("00000000-0000-0000-0000-000000000001"));

        private static async Task<(SqliteDatabase database, string path)> CreateDatabaseAsync()
        {
            string path = Path.GetTempFileName();
            string schema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0001_core_schema.sql")) +
                Environment.NewLine +
                "CREATE TABLE animal_current_ownership (animal_id TEXT PRIMARY KEY, farm_id TEXT NOT NULL, " +
                "FOREIGN KEY (animal_id) REFERENCES animals(animal_id), FOREIGN KEY (farm_id) REFERENCES farms(farm_id));" +
                Environment.NewLine +
                File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0041_animal_production_classification_history.sql"));
            var database = new SqliteDatabase("Data Source=" + path);
            await database.InitializeAsync(schema);
            await database.InitializeAsync(@"
                INSERT INTO farms (farm_id, farm_name, created_at_utc) VALUES
                    ('farm-a', 'Farm A', '2026-01-01T00:00:00Z'),
                    ('farm-b', 'Farm B', '2026-01-01T00:00:00Z');
                INSERT INTO breeds (breed_id, species_code, display_name, evidence_status)
                    VALUES ('breed-cattle', 'cattle', 'Test cattle', 'unknown');
                INSERT INTO animals (animal_id, species_code, breed_id, farm_id, sex, birth_hour,
                    dam_id, sire_id, lifecycle_status, created_at_utc)
                    VALUES ('00000000-0000-0000-0000-000000000001', 'cattle', 'breed-cattle',
                    'farm-a', 1, 0, NULL, NULL, 0, '2026-01-01T00:00:00Z');
                INSERT INTO animal_current_ownership (animal_id, farm_id)
                    VALUES ('00000000-0000-0000-0000-000000000001', 'farm-a');");
            return (database, path);
        }

        [Fact]
        public async Task AppendsChronologicalHistoryAndResolvesClassificationAtSimulationHour()
        {
            var setup = await CreateDatabaseAsync();
            try
            {
                var store = new SqliteAnimalProductionClassificationStore(setup.database);
                await store.AppendAsync("farm-a", new AnimalProductionClassification(TestAnimalId,
                    "adult", "maintenance", 10, "farm-register-1", "manager"));
                await store.AppendAsync("farm-a", new AnimalProductionClassification(TestAnimalId,
                    "adult", "lactating", 20, "farm-register-2", "manager"));

                var before = await store.GetEffectiveAtAsync(TestAnimalId, 19);
                var after = await store.GetEffectiveAtAsync(TestAnimalId, 20);
                Assert.Equal("maintenance", before.ProductionStage);
                Assert.Equal("lactating", after.ProductionStage);
                Assert.Equal(2, (await store.ReadByFarmAsync("farm-a")).Count);
                Assert.Empty(await store.ReadByFarmAsync("farm-b"));
            }
            finally { if (File.Exists(setup.path)) File.Delete(setup.path); }
        }

        [Fact]
        public async Task RejectsWrongCurrentOwnerAndOutOfOrderHistory()
        {
            var setup = await CreateDatabaseAsync();
            try
            {
                var store = new SqliteAnimalProductionClassificationStore(setup.database);
                await Assert.ThrowsAsync<SqliteException>(() => store.AppendAsync("farm-b",
                    new AnimalProductionClassification(TestAnimalId, "adult", "maintenance", 10, "ref-1", "manager")));
                await store.AppendAsync("farm-a", new AnimalProductionClassification(TestAnimalId,
                    "adult", "maintenance", 20, "ref-2", "manager"));
                await Assert.ThrowsAsync<SqliteException>(() => store.AppendAsync("farm-a",
                    new AnimalProductionClassification(TestAnimalId, "young", "growing", 15, "ref-3", "manager")));
            }
            finally { if (File.Exists(setup.path)) File.Delete(setup.path); }
        }

        [Fact]
        public async Task HistoryCannotBeUpdatedOrDeleted()
        {
            var setup = await CreateDatabaseAsync();
            try
            {
                var store = new SqliteAnimalProductionClassificationStore(setup.database);
                await store.AppendAsync("farm-a", new AnimalProductionClassification(TestAnimalId,
                    "adult", "maintenance", 10, "ref-1", "manager"));
                await Assert.ThrowsAsync<SqliteException>(() => setup.database.InitializeAsync(
                    "UPDATE animal_production_classification_history SET production_stage = 'pregnant';"));
                await Assert.ThrowsAsync<SqliteException>(() => setup.database.InitializeAsync(
                    "DELETE FROM animal_production_classification_history;"));
            }
            finally { if (File.Exists(setup.path)) File.Delete(setup.path); }
        }
    }
}