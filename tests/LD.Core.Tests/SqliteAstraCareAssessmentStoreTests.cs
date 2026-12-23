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
    public sealed class SqliteAstraCareAssessmentStoreTests
    {
        private static async Task<SqliteConnection> OpenConnectionAsync(string path)
        {
            var connection = new SqliteConnection("Data Source=" + path);
            await connection.OpenAsync();
            return connection;
        }

        [Fact]
        public async Task PersistsAssessmentQueueAndObservationProvenanceAppendOnly()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = new SqliteDatabase("Data Source=" + path);
                var migrationFiles = Directory.GetFiles(AppContext.BaseDirectory, "00*.sql")
                    .OrderBy(file => Path.GetFileName(file), StringComparer.Ordinal)
                    .ToArray();
                var migrations = migrationFiles.Select(file => new SqliteMigration(
                    Path.GetFileNameWithoutExtension(file), File.ReadAllText(file))).ToArray();
                Assert.Contains(migrations, migration => migration.MigrationId == "0032_astra_care_assessment_history");
                await new SqliteMigrationRunner(database).ApplyAsync(migrations);

                await new SqliteFarmStore(database).EnsureExistsAsync(
                    "farm-astra", "Astra Test Farm", DateTimeOffset.UtcNow);
                await using (var connection = await OpenConnectionAsync(path))
                await using (var seed = connection.CreateCommand())
                {
                    seed.CommandText = @"INSERT INTO breeds (breed_id, species_code, display_name)
                        VALUES ('bali-astra-test', 'cattle', 'Bali Astra Test');";
                    await seed.ExecuteNonQueryAsync();
                }

                var animalId = AnimalId.NewId();
                var animal = new AnimalIdentity(animalId, "cattle", "bali-astra-test",
                    "farm-astra", AnimalSex.Female, new SimulationTime(0));
                await new SqliteAnimalRepository(database).AddAsync(animal);

                var observation = new HealthObservation(animalId, new SimulationTime(10),
                    "reduced_appetite_observed", 2, "Observed feed refusal", "farm_operator");
                await new SqliteAnimalHealthStore(database).AppendObservationAsync("farm-astra", observation);

                var assessment = new AstraCareAssessment(animalId, "cattle", "check_feed_access",
                    new SimulationTime(12), 0.4, 0.7, 0.8, "operator-assessment-001",
                    new[] { observation.ObservationId });
                var store = new SqliteAstraCareAssessmentStore(database);
                Guid queueId = Guid.NewGuid();
                Guid assessmentId = await store.AppendAsync("farm-astra", queueId,
                    assessment, 1, "astra-care-priority/1");

                await using (var connection = await OpenConnectionAsync(path))
                await using (var read = connection.CreateCommand())
                {
                    read.CommandText = @"SELECT a.animal_id, a.species_code, a.action_code,
                        a.assessed_hour, a.welfare_risk, a.time_urgency, a.evidence_confidence,
                        a.queue_position, a.engine_version, s.observation_id
                        FROM astra_care_assessments a
                        JOIN astra_care_assessment_sources s ON s.assessment_id = a.assessment_id
                        WHERE a.assessment_id = $id";
                    read.Parameters.AddWithValue("$id", assessmentId.ToString("D"));
                    await using var reader = await read.ExecuteReaderAsync();
                    Assert.True(await reader.ReadAsync());
                    Assert.Equal(animalId.ToString(), reader.GetString(0));
                    Assert.Equal("cattle", reader.GetString(1));
                    Assert.Equal("check_feed_access", reader.GetString(2));
                    Assert.Equal(12, reader.GetInt64(3));
                    Assert.Equal(0.4, reader.GetDouble(4), 6);
                    Assert.Equal(0.7, reader.GetDouble(5), 6);
                    Assert.Equal(0.8, reader.GetDouble(6), 6);
                    Assert.Equal(1, reader.GetInt32(7));
                    Assert.Equal("astra-care-priority/1", reader.GetString(8));
                    Assert.Equal(observation.ObservationId.ToString("D"), reader.GetString(9));
                }

                await using (var connection = await OpenConnectionAsync(path))
                {
                    await using var update = connection.CreateCommand();
                    update.CommandText = "UPDATE astra_care_assessments SET welfare_risk = 0.9 WHERE assessment_id = $id";
                    update.Parameters.AddWithValue("$id", assessmentId.ToString("D"));
                    await Assert.ThrowsAsync<SqliteException>(() => update.ExecuteNonQueryAsync());
                    await using var delete = connection.CreateCommand();
                    delete.CommandText = "DELETE FROM astra_care_assessments WHERE assessment_id = $id";
                    delete.Parameters.AddWithValue("$id", assessmentId.ToString("D"));
                    await Assert.ThrowsAsync<SqliteException>(() => delete.ExecuteNonQueryAsync());
                }
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
