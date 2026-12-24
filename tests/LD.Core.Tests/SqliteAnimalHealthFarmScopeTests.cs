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
    public sealed class SqliteAnimalHealthFarmScopeTests
    {
        [Fact]
        public async Task ConditionAndObservationHistoryCanBeReadWithinFarmBoundary()
        {
            var path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                var animalId = await SeedAnimalAsync(path);
                var store = new SqliteAnimalHealthStore(database);

                await SetAnimalFarmAsync(path, animalId, "farm-previous");
                await store.AppendConditionAsync("farm-previous",
                    new AnimalConditionSnapshot(animalId, new SimulationTime(10), 120, 3, 90, 90, 10));
                await SetAnimalFarmAsync(path, animalId, "farm-current");
                await store.AppendConditionAsync("farm-current",
                    new AnimalConditionSnapshot(animalId, new SimulationTime(12), 125, 3.1, 92, 91, 8));
                await SetAnimalFarmAsync(path, animalId, "farm-previous");
                await store.AppendObservationAsync("farm-previous",
                    new HealthObservation(animalId, new SimulationTime(10), "reduced_appetite", 2));
                await SetAnimalFarmAsync(path, animalId, "farm-current");
                await store.AppendObservationAsync("farm-current",
                    new HealthObservation(animalId, new SimulationTime(12), "cough_observed", 1));

                var allConditions = await store.ReadConditionsByAnimalAsync(animalId);
                var currentConditions = await store.ReadConditionsByAnimalAndFarmAsync(animalId, "farm-current");
                var allObservations = await store.ReadObservationsByAnimalAsync(animalId);
                var currentObservations = await store.ReadObservationsByAnimalAndFarmAsync(animalId, "farm-current");

                Assert.Equal(2, allConditions.Count);
                var currentCondition = Assert.Single(currentConditions);
                Assert.Equal("farm-current", currentCondition.FarmId);
                Assert.Equal(125, currentCondition.LiveWeightKg);
                Assert.Equal(2, allObservations.Count);
                var currentObservation = Assert.Single(currentObservations);
                Assert.Equal("farm-current", currentObservation.FarmId);
                Assert.Equal("cough_observed", currentObservation.SignCode);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [Fact]
        public async Task FarmScopedHealthReadsRejectBlankFarmId()
        {
            var path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                var store = new SqliteAnimalHealthStore(database);
                var animalId = AnimalId.NewId();
                await Assert.ThrowsAsync<ArgumentException>(() =>
                    store.ReadConditionsByAnimalAndFarmAsync(animalId, " "));
                await Assert.ThrowsAsync<ArgumentException>(() =>
                    store.ReadObservationsByAnimalAndFarmAsync(animalId, ""));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        private static async Task<SqliteDatabase> CreateDatabaseAsync(string path)
        {
            var files = Directory.GetFiles(AppContext.BaseDirectory, "00*.sql")
                .OrderBy(file => Path.GetFileName(file), StringComparer.Ordinal).ToArray();
            string schema = string.Join(Environment.NewLine, files.Select(File.ReadAllText));
            var database = new SqliteDatabase("Data Source=" + path);
            await database.InitializeAsync(schema);
            await using var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO farms (farm_id, farm_name, created_at_utc)
                    VALUES ('farm-previous', 'Previous Farm', '2026-12-24T00:00:00Z'),
                           ('farm-current', 'Current Farm', '2026-12-24T00:00:00Z');
                INSERT INTO breeds (breed_id, species_code, display_name)
                    VALUES ('health-bali', 'cattle', 'Health Bali Cattle');
                INSERT INTO animals (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
                    VALUES ($animal, 'cattle', 'health-bali', 'farm-current', 1, 0, '2026-12-24T00:00:00Z');
                INSERT INTO animal_current_ownership (animal_id, farm_id) VALUES ($animal, 'farm-current')";
            command.Parameters.AddWithValue("$animal", AnimalId.NewId().ToString());
            // The caller needs the same animal ID used by the seed.
            await command.ExecuteNonQueryAsync();
            return database;
        }

        private static async Task SetAnimalFarmAsync(string path, AnimalId animalId, string farmId)
        {
            await using var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "UPDATE animals SET farm_id = $farm WHERE animal_id = $animal";
            command.Parameters.AddWithValue("$farm", farmId);
            command.Parameters.AddWithValue("$animal", animalId.ToString());
            await command.ExecuteNonQueryAsync();
        }

        private static async Task<AnimalId> SeedAnimalAsync(string path)
        {
            // Read the single seeded animal ID from the database.
            await using var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT animal_id FROM animals WHERE breed_id = 'health-bali'";
            var value = (string)await command.ExecuteScalarAsync();
            if (!AnimalId.TryParse(value, out var animalId))
                throw new InvalidOperationException("Seeded animal ID is invalid.");
            return animalId;
        }
    }
}