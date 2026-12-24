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
    public sealed class SqliteHorseCareerFarmScopeTests
    {
        [Fact]
        public async Task FarmScopedCareerHistoryPreservesRaceTimeOwnershipProvenance()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                AnimalId horseId = await SeedHorseAsync(path);
                var store = new SqliteHorseCareerStore(database);
                Guid firstRace = Guid.NewGuid();
                await store.AppendResultAsync("farm-first", firstRace, horseId,
                    new SimulationTime(10), 1, 62.5, 600m);

                await new SqliteAnimalOwnershipStore(database).TransferAsync(
                    horseId, "farm-first", "farm-second",
                    new SimulationTime(20), "horse-career-transfer");

                Guid secondRace = Guid.NewGuid();
                await store.AppendResultAsync("farm-second", secondRace, horseId,
                    new SimulationTime(30), 2, 65.0, 300m);

                var firstFarmHistory = await store.ReadByHorseAndFarmAsync(horseId, "farm-first");
                var secondFarmHistory = await store.ReadByHorseAndFarmAsync(horseId, "farm-second");
                Assert.Single(firstFarmHistory);
                Assert.Single(secondFarmHistory);
                Assert.Equal(firstRace, firstFarmHistory[0].RaceId);
                Assert.Equal(secondRace, secondFarmHistory[0].RaceId);
                Assert.Equal("farm-first", firstFarmHistory[0].FarmId);
                Assert.Equal("farm-second", secondFarmHistory[0].FarmId);

                var firstSummary = await store.GetCareerSummaryByHorseAndFarmAsync(horseId, "farm-first");
                var secondSummary = await store.GetCareerSummaryByHorseAndFarmAsync(horseId, "farm-second");
                Assert.Equal(1, firstSummary.Starts);
                Assert.Equal(1, firstSummary.Wins);
                Assert.Equal(600m, firstSummary.CareerPrizeMoney);
                Assert.Equal(1, secondSummary.Starts);
                Assert.Equal(0, secondSummary.Wins);
                Assert.Equal(300m, secondSummary.CareerPrizeMoney);

                // Trusted all-history reads remain available for global career views.
                Assert.Equal(2, (await store.ReadByHorseAsync(horseId)).Count);
                Assert.Equal(2, (await store.GetCareerSummaryAsync(horseId)).Starts);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task FarmScopedCareerQueriesRejectBlankFarmId()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                var store = new SqliteHorseCareerStore(database);
                AnimalId horseId = AnimalId.NewId();
                await Assert.ThrowsAsync<ArgumentException>(() =>
                    store.ReadByHorseAndFarmAsync(horseId, " "));
                await Assert.ThrowsAsync<ArgumentException>(() =>
                    store.GetCareerSummaryByHorseAndFarmAsync(horseId, ""));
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
            string schema = string.Join(Environment.NewLine, files.Select(File.ReadAllText));
            var database = new SqliteDatabase("Data Source=" + path);
            await database.InitializeAsync(schema);
            await using var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO farms (farm_id, farm_name, created_at_utc)
                    VALUES ('farm-first', 'First Farm', '2026-12-24T00:00:00Z'),
                           ('farm-second', 'Second Farm', '2026-12-24T00:00:00Z');
                INSERT INTO breeds (breed_id, species_code, display_name)
                    VALUES ('career-thoroughbred', 'horse', 'Career Thoroughbred')";
            await command.ExecuteNonQueryAsync();
            return database;
        }

        private static async Task<AnimalId> SeedHorseAsync(string path)
        {
            AnimalId horseId = AnimalId.NewId();
            await using var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO animals
                    (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
                    VALUES ($horse, 'horse', 'career-thoroughbred', 'farm-first', 1, 0, '2026-12-24T00:00:00Z');
                INSERT INTO animal_current_ownership (animal_id, farm_id)
                    VALUES ($horse, 'farm-first')";
            command.Parameters.AddWithValue("$horse", horseId.ToString());
            await command.ExecuteNonQueryAsync();
            return horseId;
        }
    }
}
