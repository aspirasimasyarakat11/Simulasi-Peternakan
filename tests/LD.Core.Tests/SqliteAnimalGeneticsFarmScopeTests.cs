using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqliteAnimalGeneticsFarmScopeTests
    {
        [Fact]
        public async Task GenotypeAndEvaluationHistoryFollowCurrentOwnership()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                AnimalId animalId = await SeedAnimalAsync(path);
                var store = new SqliteAnimalGeneticsStore(database);
                await store.SaveGenotypeAsync(new GenotypeProfile(animalId, "cattle",
                    new[] { new LocusGenotype("coat_marker", "A", "a") }));
                await store.SaveEvaluationAsync(new GeneticEvaluation(animalId, "cattle",
                    new Dictionary<string, double> { ["milk_merit"] = 12.5 }),
                    new SimulationTime(10));

                Assert.NotNull(await store.LoadGenotypeByAnimalAndFarmAsync(animalId, "farm-previous"));
                Assert.Single(await store.ReadEvaluationsByAnimalAndFarmAsync(animalId, "farm-previous"));

                await new SqliteAnimalOwnershipStore(database).TransferAsync(
                    animalId, "farm-previous", "farm-current",
                    new SimulationTime(11), "genetics-history-transfer");

                Assert.Null(await store.LoadGenotypeByAnimalAndFarmAsync(animalId, "farm-previous"));
                Assert.Empty(await store.ReadEvaluationsByAnimalAndFarmAsync(animalId, "farm-previous"));

                var currentGenotype = await store.LoadGenotypeByAnimalAndFarmAsync(animalId, "farm-current");
                Assert.NotNull(currentGenotype);
                Assert.Equal("A", currentGenotype.GetLocus("coat_marker").MaternalAllele);
                var currentEvaluations = await store.ReadEvaluationsByAnimalAndFarmAsync(animalId, "farm-current");
                var evaluation = Assert.Single(currentEvaluations);
                Assert.Equal(10, evaluation.EvaluatedAt.TotalHours);
                Assert.Equal(12.5, evaluation.Evaluation.TraitValues["milk_merit"]);

                // Existing unscoped administrative reads remain available.
                Assert.NotNull(await store.LoadGenotypeAsync(animalId));
                Assert.Single(await store.ReadEvaluationsByAnimalAsync(animalId));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task FarmScopedGeneticReadsRejectBlankFarmId()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                var store = new SqliteAnimalGeneticsStore(database);
                AnimalId animalId = AnimalId.NewId();
                await Assert.ThrowsAsync<ArgumentException>(() =>
                    store.LoadGenotypeByAnimalAndFarmAsync(animalId, " "));
                await Assert.ThrowsAsync<ArgumentException>(() =>
                    store.ReadEvaluationsByAnimalAndFarmAsync(animalId, ""));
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
                    VALUES ('farm-previous', 'Previous Farm', '2026-12-24T00:00:00Z'),
                           ('farm-current', 'Current Farm', '2026-12-24T00:00:00Z');
                INSERT INTO breeds (breed_id, species_code, display_name)
                    VALUES ('genetics-bali', 'cattle', 'Genetics Bali Cattle')";
            await command.ExecuteNonQueryAsync();
            return database;
        }

        private static async Task<AnimalId> SeedAnimalAsync(string path)
        {
            var animalId = AnimalId.NewId();
            await using var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO animals
                    (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
                    VALUES ($animal, 'cattle', 'genetics-bali', 'farm-previous', 1, 0, '2026-12-24T00:00:00Z');
                INSERT INTO animal_current_ownership (animal_id, farm_id)
                    VALUES ($animal, 'farm-previous')";
            command.Parameters.AddWithValue("$animal", animalId.ToString());
            await command.ExecuteNonQueryAsync();
            return animalId;
        }
    }
}
