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
    public sealed class SqlitePigletNeonatalObservationTests
    {
        [Fact]
        public async Task RecordsAndReadsMeasuredPigletCareAndCrossFosteringObservations()
        {
            var path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                const string farm = "piglet-care-farm";
                await new SqliteFarmStore(database).EnsureExistsAsync(farm, "Piglet Care Farm", DateTimeOffset.UtcNow);
                await new SqliteBreedCatalogStore(database).EnsureDefaultsAsync(DefaultLivestockBreedCatalog.Create());
                var sow = new AnimalIdentity(AnimalId.NewId(), "pig", "landrace", farm,
                    AnimalSex.Female, new SimulationTime(10));
                var foster = new AnimalIdentity(AnimalId.NewId(), "pig", "yorkshire", farm,
                    AnimalSex.Female, new SimulationTime(10));
                var boar = new AnimalIdentity(AnimalId.NewId(), "pig", "duroc", farm,
                    AnimalSex.Male, new SimulationTime(10));
                await new SqliteAnimalRepository(database).AddAsync(sow);
                await new SqliteAnimalRepository(database).AddAsync(foster);
                await new SqliteAnimalRepository(database).AddAsync(boar);
                var piglet = new AnimalIdentity(AnimalId.NewId(), "pig", "landrace", farm,
                    AnimalSex.Male, new SimulationTime(100), sow.Id, boar.Id);
                await new SqliteAnimalRepository(database).AddAsync(piglet);

                var store = new SqlitePigletNeonatalObservationStore(database);
                await store.RecordAsync(new PigletNeonatalObservation(piglet.Id, sow.Id, farm,
                    new SimulationTime(100), new SimulationTime(102), 1.42, "alert",
                    new SimulationTime(101), 240, 22.5, "alive_observed", notes: "Observed nursing."));
                await store.RecordAsync(new PigletNeonatalObservation(piglet.Id, foster.Id, farm,
                    new SimulationTime(100), new SimulationTime(105), null, "alert",
                    null, null, null, "alive_observed", notes: "Cross-fostered; dam identity unchanged."));

                var records = await store.ReadByFarmAsync(farm);
                Assert.Equal(2, records.Count);
                Assert.Equal(piglet.Id, records[0].PigletId);
                Assert.Equal(sow.Id, records[0].NursingDamId.Value);
                Assert.Equal(1.42, records[0].BirthWeightKg.Value, 3);
                Assert.Equal(new SimulationTime(101), records[0].FirstColostrumAt.Value);
                Assert.Equal(240, records[0].ColostrumVolumeMl.Value, 3);
                Assert.Equal(22.5, records[0].ColostrumBrixPercent.Value, 3);
                Assert.Equal(foster.Id, records[1].NursingDamId.Value);
                Assert.Equal("Cross-fostered; dam identity unchanged.", records[1].Notes);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [Fact]
        public async Task RejectsWrongSpeciesFarmBirthAndInvalidNursingDam()
        {
            var path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                await new SqliteFarmStore(database).EnsureExistsAsync("farm-a", "Farm A", DateTimeOffset.UtcNow);
                await new SqliteFarmStore(database).EnsureExistsAsync("farm-b", "Farm B", DateTimeOffset.UtcNow);
                await new SqliteBreedCatalogStore(database).EnsureDefaultsAsync(DefaultLivestockBreedCatalog.Create());
                var piglet = new AnimalIdentity(AnimalId.NewId(), "pig", "landrace", "farm-a",
                    AnimalSex.Female, new SimulationTime(200));
                var cattle = new AnimalIdentity(AnimalId.NewId(), "cattle", "bali", "farm-a",
                    AnimalSex.Female, new SimulationTime(200));
                var boar = new AnimalIdentity(AnimalId.NewId(), "pig", "duroc", "farm-a",
                    AnimalSex.Male, new SimulationTime(100));
                await new SqliteAnimalRepository(database).AddAsync(piglet);
                await new SqliteAnimalRepository(database).AddAsync(cattle);
                await new SqliteAnimalRepository(database).AddAsync(boar);
                var store = new SqlitePigletNeonatalObservationStore(database);
                Assert.Throws<ArgumentException>(() => new PigletNeonatalObservation(piglet.Id, piglet.Id,
                    "farm-a", new SimulationTime(200), new SimulationTime(201), null, "not_assessed",
                    null, null, null, "unknown"));

                var wrongFarm = new PigletNeonatalObservation(piglet.Id, null, "farm-b",
                    new SimulationTime(200), new SimulationTime(201), null, "not_assessed",
                    null, null, null, "unknown");
                await Assert.ThrowsAsync<SqliteException>(() => store.RecordAsync(wrongFarm));
                var wrongBirth = new PigletNeonatalObservation(piglet.Id, null, "farm-a",
                    new SimulationTime(199), new SimulationTime(201), null, "not_assessed",
                    null, null, null, "unknown");
                await Assert.ThrowsAsync<SqliteException>(() => store.RecordAsync(wrongBirth));
                var wrongNursingDam = new PigletNeonatalObservation(piglet.Id, boar.Id, "farm-a",
                    new SimulationTime(200), new SimulationTime(201), null, "not_assessed",
                    null, null, null, "unknown");
                await Assert.ThrowsAsync<SqliteException>(() => store.RecordAsync(wrongNursingDam));
                Assert.Empty(await store.ReadByFarmAsync("farm-a"));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [Fact]
        public async Task KeepsEventsAppendOnlyAndValidatesMortalityEvidence()
        {
            var path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                const string farm = "piglet-append-only-farm";
                await new SqliteFarmStore(database).EnsureExistsAsync(farm, "Piglet Append Only Farm", DateTimeOffset.UtcNow);
                await new SqliteBreedCatalogStore(database).EnsureDefaultsAsync(DefaultLivestockBreedCatalog.Create());
                var piglet = new AnimalIdentity(AnimalId.NewId(), "pig", "landrace", farm,
                    AnimalSex.Female, new SimulationTime(10));
                await new SqliteAnimalRepository(database).AddAsync(piglet);
                var store = new SqlitePigletNeonatalObservationStore(database);
                await Assert.ThrowsAsync<ArgumentException>(() => Task.Run(() =>
                    new PigletNeonatalObservation(piglet.Id, null, farm,
                        new SimulationTime(10), new SimulationTime(11), null, "not_assessed",
                        null, null, null, "deceased_observed")));
                await store.RecordAsync(new PigletNeonatalObservation(piglet.Id, null, farm,
                    new SimulationTime(10), new SimulationTime(11), null, "not_assessed",
                    null, null, null, "deceased_observed", "observed stillbirth after live birth record"));

                await using var connection = new SqliteConnection($"Data Source={path}");
                await connection.OpenAsync();
                await using var update = connection.CreateCommand();
                update.CommandText = "UPDATE piglet_neonatal_observations SET vigor_observation_code='alert' WHERE piglet_id=$id";
                update.Parameters.AddWithValue("$id", piglet.Id.ToString());
                await Assert.ThrowsAsync<SqliteException>(() => update.ExecuteNonQueryAsync());
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }


        [Fact]
        public async Task DatabaseRejectsSelfNursingEvenWhenInsertedDirectly()
        {
            var path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                const string farm = "piglet-self-nursing-db-guard";
                await new SqliteFarmStore(database).EnsureExistsAsync(farm, "Self Nursing Guard Farm", DateTimeOffset.UtcNow);
                await new SqliteBreedCatalogStore(database).EnsureDefaultsAsync(DefaultLivestockBreedCatalog.Create());
                var piglet = new AnimalIdentity(AnimalId.NewId(), "pig", "landrace", farm,
                    AnimalSex.Female, new SimulationTime(10));
                await new SqliteAnimalRepository(database).AddAsync(piglet);

                await using var connection = new SqliteConnection($"Data Source={path}");
                await connection.OpenAsync();
                await using var insert = connection.CreateCommand();
                insert.CommandText = @"INSERT INTO piglet_neonatal_observations
                    (piglet_id, farm_id, birth_hour, recorded_hour, vigor_observation_code,
                     nursing_dam_id, survival_observation_code, created_at_utc)
                    VALUES ($piglet, $farm, 10, 11, 'not_assessed', $dam, 'unknown', $created)";
                insert.Parameters.AddWithValue("$piglet", piglet.Id.ToString());
                insert.Parameters.AddWithValue("$farm", farm);
                insert.Parameters.AddWithValue("$dam", piglet.Id.ToString());
                insert.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
                await Assert.ThrowsAsync<SqliteException>(() => insert.ExecuteNonQueryAsync());
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        private static async Task<SqliteDatabase> CreateDatabaseAsync(string path)
        {
            var database = new SqliteDatabase($"Data Source={path}");
            var migrationFiles = Directory.GetFiles(AppContext.BaseDirectory, "????_*.sql")
                .OrderBy(x => x, StringComparer.Ordinal).ToArray();
            var migrations = migrationFiles.Select(file => new SqliteMigration(
                Path.GetFileNameWithoutExtension(file), File.ReadAllText(file))).ToArray();
            await new SqliteMigrationRunner(database).ApplyAsync(migrations);
            return database;
        }
    }
}
