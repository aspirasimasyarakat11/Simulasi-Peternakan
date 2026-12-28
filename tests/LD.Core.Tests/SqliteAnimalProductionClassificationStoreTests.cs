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
        private static async Task<(SqliteDatabase database, string path, AnimalId animalId)> CreateDatabaseAsync()
        {
            string path = Path.GetTempFileName();
            string schema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0001_core_schema.sql")) +
                Environment.NewLine + File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0009_animal_ownership.sql")) +
                Environment.NewLine + File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0041_animal_production_classification_history.sql"));
            var database = new SqliteDatabase("Data Source=" + path);
            await database.InitializeAsync(schema);
            await database.InitializeAsync(@"
                INSERT INTO farms (farm_id, name, created_at_utc) VALUES
                    ('farm-a', 'Farm A', '2026-01-01T00:00:00Z'),
                    ('farm-b', 'Farm B', '2026-01-01T00:00:00Z');
                INSERT INTO breeds (breed_id, species_code, display_name, evidence_status)
                    VALUES ('breed-cattle', 'cattle', 'Test cattle', 'unknown');
                INSERT INTO animals (animal_id, species_code, breed_id, farm_id, sex, birth_hour,
                    dam_id, sire_id, lifecycle_status, created_at_utc)
                    VALUES ('animal-1', 'cattle', 'breed-cattle', 'farm-a', 'female', 0,
                    NULL, NULL, 'alive', '2026-01-01T00:00:00Z');
                INSERT INTO animal_current_ownership (animal_id, farm_id) VALUES ('animal-1', 'farm-a');");
            return (database, path, AnimalId.Parse("animal-1"));
        }

        [Fact]
        public async Task AppendsChronologicalHistoryAndResolvesClassificationAtSimulationHour()
        {
            var setup = await CreateDatabaseAsync();
            try
            {
                var store = new SqliteAnimalProductionClassificationStore(setup.database);
                await store.AppendAsync("farm-a", new AnimalProductionClassification(setup.animalId,
                    "adult", "maintenance", 10, "farm-register-1", "manager"));
                await store.AppendAsync("farm-a", new AnimalProductionClassification(setup.animalId,
                    "adult", "lactating", 20, "farm-register-2", "manager"));

                var before = await store.GetEffectiveAtAsync(setup.animalId, 19);
                var after = await store.GetEffectiveAtAsync(setup.animalId, 20);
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
                    new AnimalProductionClassification(setup.animalId, "adult", "maintenance", 10, "ref-1", "manager")));
                await store.AppendAsync("farm-a", new AnimalProductionClassification(setup.animalId,
                    "adult", "maintenance", 20, "ref-2", "manager"));
                await Assert.ThrowsAsync<SqliteException>(() => store.AppendAsync("farm-a",
                    new AnimalProductionClassification(setup.animalId, "young", "growing", 15, "ref-3", "manager")));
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
                await store.AppendAsync("farm-a", new AnimalProductionClassification(setup.animalId,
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