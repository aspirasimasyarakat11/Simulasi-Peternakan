using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using LivestockDynasty.Species;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqliteCattleNeonatalObservationTests
    {
        [Fact]
        public async Task RecordsAndReadsMeasuredCalfBirthAndEarlyCareObservations()
        {
            var path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                const string farm = "calf-record-farm";
                await new SqliteFarmStore(database).EnsureExistsAsync(farm, "Calf Record Farm", DateTimeOffset.UtcNow);
                await new SqliteBreedCatalogStore(database).EnsureDefaultsAsync(DefaultLivestockBreedCatalog.Create());
                var calf = new AnimalIdentity(AnimalId.NewId(), "cattle", "bali", farm,
                    AnimalSex.Female, new SimulationTime(100));
                await new SqliteAnimalRepository(database).AddAsync(calf);

                var observation = new CattleNeonatalObservation(calf.Id, farm,
                    new SimulationTime(100), new SimulationTime(103), 31.8,
                    "alert", "assisted_reported", new SimulationTime(108),
                    new SimulationTime(105), 1800, 23.5, "Observed suckling and standing.");
                var store = new SqliteCattleNeonatalObservationStore(database);
                await store.RecordAsync(observation);

                var persisted = Assert.Single(await store.ReadByFarmAsync(farm));
                Assert.Equal(calf.Id, persisted.CalfId);
                Assert.Equal(new SimulationTime(100), persisted.BirthAt);
                Assert.Equal(new SimulationTime(103), persisted.RecordedAt);
                Assert.Equal(31.8, persisted.BirthWeightKg.Value, 3);
                Assert.Equal("alert", persisted.VigorObservationCode);
                Assert.Equal("assisted_reported", persisted.CalvingAssistanceCode);
                Assert.Equal(new SimulationTime(108), persisted.FirstStandingAt.Value);
                Assert.Equal(new SimulationTime(105), persisted.FirstColostrumAt.Value);
                Assert.Equal(1800, persisted.ColostrumVolumeMl.Value, 3);
                Assert.Equal(23.5, persisted.ColostrumBrixPercent.Value, 3);
                Assert.Equal("Observed suckling and standing.", persisted.Notes);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task RejectsRecordsForAnimalsNotOwnedByFarmOrWithMismatchedBirthTime()
        {
            var path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                await new SqliteFarmStore(database).EnsureExistsAsync("farm-a", "Farm A", DateTimeOffset.UtcNow);
                await new SqliteFarmStore(database).EnsureExistsAsync("farm-b", "Farm B", DateTimeOffset.UtcNow);
                await new SqliteBreedCatalogStore(database).EnsureDefaultsAsync(DefaultLivestockBreedCatalog.Create());
                var calf = new AnimalIdentity(AnimalId.NewId(), "cattle", "bali", "farm-a",
                    AnimalSex.Male, new SimulationTime(200));
                await new SqliteAnimalRepository(database).AddAsync(calf);
                var store = new SqliteCattleNeonatalObservationStore(database);

                var wrongFarm = new CattleNeonatalObservation(calf.Id, "farm-b",
                    new SimulationTime(200), new SimulationTime(201), null,
                    "not_assessed", "unknown", null, null, null, null);
                await Assert.ThrowsAsync<SqliteException>(() => store.RecordAsync(wrongFarm));

                var wrongBirth = new CattleNeonatalObservation(calf.Id, "farm-a",
                    new SimulationTime(199), new SimulationTime(201), null,
                    "not_assessed", "unknown", null, null, null, null);
                await Assert.ThrowsAsync<SqliteException>(() => store.RecordAsync(wrongBirth));
                Assert.Empty(await store.ReadByFarmAsync("farm-a"));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task ObservationIsAppendOnlyAndInputValidationRejectsImpossibleTimes()
        {
            var path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                const string farm = "append-only-calf-farm";
                await new SqliteFarmStore(database).EnsureExistsAsync(farm, "Append Only Calf Farm", DateTimeOffset.UtcNow);
                await new SqliteBreedCatalogStore(database).EnsureDefaultsAsync(DefaultLivestockBreedCatalog.Create());
                var calf = new AnimalIdentity(AnimalId.NewId(), "cattle", "bali", farm,
                    AnimalSex.Female, new SimulationTime(10));
                await new SqliteAnimalRepository(database).AddAsync(calf);
                var store = new SqliteCattleNeonatalObservationStore(database);
                var observation = new CattleNeonatalObservation(calf.Id, farm,
                    new SimulationTime(10), new SimulationTime(10), null,
                    "not_assessed", "unknown", null, null, null, null);
                await store.RecordAsync(observation);

                await using var connection = new SqliteConnection($"Data Source={path}");
                await connection.OpenAsync();
                await using var update = connection.CreateCommand();
                update.CommandText = "UPDATE cattle_neonatal_records SET vigor_observation_code='alert' WHERE calf_id=$id";
                update.Parameters.AddWithValue("$id", calf.Id.ToString());
                await Assert.ThrowsAsync<SqliteException>(() => update.ExecuteNonQueryAsync());
                await Assert.ThrowsAsync<ArgumentException>(() => Task.Run(() =>
                    new CattleNeonatalObservation(calf.Id, farm, new SimulationTime(10),
                        new SimulationTime(9), null, "not_assessed", "unknown",
                        null, null, null, null)));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        private static async Task<SqliteDatabase> CreateDatabaseAsync(string path)
        {
            var database = new SqliteDatabase($"Data Source={path}");
            var migrationFiles = Directory.GetFiles(AppContext.BaseDirectory, "????_*.sql")
                .OrderBy(x => x, StringComparer.Ordinal).ToArray();
            Assert.NotEmpty(migrationFiles);
            var migrations = migrationFiles.Select(file => new SqliteMigration(
                Path.GetFileNameWithoutExtension(file), File.ReadAllText(file))).ToArray();
            await new SqliteMigrationRunner(database).ApplyAsync(migrations);
            return database;
        }
    }
}
