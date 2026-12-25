using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqliteHorseTrainingFarmScopeTests
    {
        [Fact]
        public async Task TrainingAndRecoveryHistoryRemainAttributedToFarmAtSessionTime()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                AnimalId horseId = await SeedHorseAsync(path);
                var trainingStore = new SqliteHorseTrainingStore(database);
                var recoveryStore = new SqliteHorseTrainingRecoveryStore(database);

                var firstSession = HorseTrainingSessionRecord.Create(horseId,
                    new SimulationTime(10), new SimulationTime(11),
                    HorseTrainingDiscipline.Flatwork, HorseTrainingIntensity.Moderate,
                    4.5, 132);
                await trainingStore.AppendAsync("farm-first", firstSession);
                var mismatchedRecovery = HorseTrainingRecoveryObservationRecord.Create(
                    horseId, firstSession.RecordId, 5, 96, 18, "standard_1_5_15");
                await Assert.ThrowsAsync<SqliteException>(() =>
                    recoveryStore.AppendAsync("farm-second", mismatchedRecovery));

                var firstRecovery = HorseTrainingRecoveryObservationRecord.Create(
                    horseId, firstSession.RecordId, 5, 96, 18, "standard_1_5_15");
                await recoveryStore.AppendAsync("farm-first", firstRecovery);

                var ownershipStore = new SqliteAnimalOwnershipStore(database);
                await ownershipStore.TransferAsync(
                    horseId, "farm-first", "farm-second",
                    new SimulationTime(20), "horse-training-transfer");
                Assert.Equal("farm-second", await ownershipStore.GetCurrentOwnerAsync(horseId));

                await using (var ownershipCheck = await database.OpenConnectionAsync(CancellationToken.None))
                await using (var command = ownershipCheck.CreateCommand())
                {
                    command.CommandText = @"SELECT COUNT(*) FROM animals a
                        INNER JOIN animal_current_ownership o ON o.animal_id = a.animal_id
                        WHERE a.animal_id = $horse AND a.species_code = 'horse'
                          AND o.farm_id = 'farm-second'";
                    command.Parameters.AddWithValue("$horse", horseId.ToString());
                    Assert.Equal(1L, (long)await command.ExecuteScalarAsync());
                }

                var secondSession = HorseTrainingSessionRecord.Create(horseId,
                    new SimulationTime(30), new SimulationTime(31),
                    HorseTrainingDiscipline.RaceConditioning, HorseTrainingIntensity.Light,
                    3.0, 120);
                await trainingStore.AppendAsync("farm-second", secondSession);
                var secondRecovery = HorseTrainingRecoveryObservationRecord.Create(
                    horseId, secondSession.RecordId, 10, 78, 15, "standard_1_5_15");
                await recoveryStore.AppendAsync("farm-second", secondRecovery);

                var firstTraining = await trainingStore.ReadByHorseAndFarmAsync(horseId, "farm-first");
                var secondTraining = await trainingStore.ReadByHorseAndFarmAsync(horseId, "farm-second");
                Assert.Single(firstTraining);
                Assert.Single(secondTraining);
                Assert.Equal(firstSession.RecordId, firstTraining[0].RecordId);
                Assert.Equal(secondSession.RecordId, secondTraining[0].RecordId);
                Assert.Equal("farm-first", firstTraining[0].FarmId);
                Assert.Equal("farm-second", secondTraining[0].FarmId);
                var firstFarmSessions = await trainingStore.ReadByFarmAsync("farm-first");
                var secondFarmSessions = await trainingStore.ReadByFarmAsync("farm-second");
                Assert.Single(firstFarmSessions);
                Assert.Single(secondFarmSessions);
                Assert.Equal(firstSession.RecordId, firstFarmSessions[0].RecordId);
                Assert.Equal(secondSession.RecordId, secondFarmSessions[0].RecordId);
                var firstLedger = await trainingStore.LoadLedgerByHorseAndFarmAsync(horseId, "farm-first");
                var secondLedger = await trainingStore.LoadLedgerByHorseAndFarmAsync(horseId, "farm-second");
                Assert.Single(firstLedger.Records);
                Assert.Single(secondLedger.Records);
                Assert.Equal(firstSession.RecordId, firstLedger.Records[0].RecordId);
                Assert.Equal(secondSession.RecordId, secondLedger.Records[0].RecordId);

                var firstObservations = await recoveryStore.ReadByHorseAndFarmAsync(horseId, "farm-first");
                var secondObservations = await recoveryStore.ReadByHorseAndFarmAsync(horseId, "farm-second");
                Assert.Single(firstObservations);
                Assert.Single(secondObservations);
                Assert.Equal(firstSession.RecordId, firstObservations[0].TrainingRecordId);
                Assert.Equal(secondSession.RecordId, secondObservations[0].TrainingRecordId);
                Assert.Single(await recoveryStore.ReadByTrainingSessionAndFarmAsync(
                    firstSession.RecordId, "farm-first"));
                Assert.Empty(await recoveryStore.ReadByTrainingSessionAndFarmAsync(
                    firstSession.RecordId, "farm-second"));

                // Global reads remain available for trusted cross-farm career summaries.
                Assert.Equal(2, (await trainingStore.ReadByHorseAsync(horseId)).Count);
                Assert.Equal(2, (await recoveryStore.ReadByHorseAsync(horseId)).Count);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task FarmScopedTrainingAndRecoveryReadsRejectBlankFarmIds()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                var trainingStore = new SqliteHorseTrainingStore(database);
                var recoveryStore = new SqliteHorseTrainingRecoveryStore(database);
                AnimalId horseId = AnimalId.NewId();

                await Assert.ThrowsAsync<ArgumentException>(() =>
                    trainingStore.ReadByHorseAndFarmAsync(horseId, " "));
                await Assert.ThrowsAsync<ArgumentException>(() =>
                    trainingStore.LoadLedgerByHorseAndFarmAsync(horseId, " "));
                await Assert.ThrowsAsync<ArgumentException>(() =>
                    trainingStore.ReadByFarmAsync(" "));
                await Assert.ThrowsAsync<ArgumentException>(() =>
                    recoveryStore.ReadByHorseAndFarmAsync(horseId, ""));
                await Assert.ThrowsAsync<ArgumentException>(() =>
                    recoveryStore.ReadByTrainingSessionAndFarmAsync(Guid.NewGuid(), " "));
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
                    VALUES ('training-thoroughbred', 'horse', 'Training Thoroughbred')";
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
                    VALUES ($horse, 'horse', 'training-thoroughbred', 'farm-first', 1, 0, '2026-12-24T00:00:00Z');
                INSERT INTO animal_current_ownership (animal_id, farm_id)
                    VALUES ($horse, 'farm-first')";
            command.Parameters.AddWithValue("$horse", horseId.ToString());
            await command.ExecuteNonQueryAsync();
            return horseId;
        }
    }
}
