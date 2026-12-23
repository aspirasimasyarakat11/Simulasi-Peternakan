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
    public sealed class SqliteReproductiveCycleStoreTests
    {
        [Fact]
        public async Task GestationCyclePersistsAndCompletesWithPostpartumRecoveryWindow()
        {
            var path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                const string farm = "gestation-farm";
                await new SqliteFarmStore(database).EnsureExistsAsync(farm, "Gestation Farm", DateTimeOffset.UtcNow);
                await new SqliteBreedCatalogStore(database).EnsureDefaultsAsync(DefaultLivestockBreedCatalog.Create());
                var (dam, sire) = await AddCattleParentsAsync(database, farm);

                var started = new SimulationTime(5000);
                const long gestationHours = 283 * 24;
                const long recoveryHours = 45 * 24;
                var profile = new ReproductionProfile("cattle", ReproductiveCycleType.Gestation,
                    3000, 2400, gestationHours, recoveryHours, 1, 1);
                var policy = CreatePolicy(profile, 9000, 8500, 70, 0.125);
                var cycle = new ReproductiveCycle(Guid.NewGuid(), dam.Id, "cattle",
                    ReproductiveCycleType.Gestation, started, gestationHours, 1, 1, sire.Id);
                var store = new SqliteReproductiveCycleStore(database);

                await store.AppendAsync(farm, cycle, profile, policy);
                var active = Assert.Single(await store.ReadActiveByDamAsync(farm, dam.Id));
                Assert.Equal(ReproductiveCycleStatus.InProgress, active.Status);
                Assert.Equal(started.TotalHours + gestationHours, active.DueAt.TotalHours);
                Assert.Null(active.NextEligibleAt);
                Assert.NotNull(active.PolicySnapshot);
                Assert.Equal(policy.MinimumFemaleAgeHours, active.PolicySnapshot.MinimumFemaleAgeHours);
                Assert.Equal(policy.MaximumFemaleAgeHours, active.PolicySnapshot.MaximumFemaleAgeHours);
                Assert.Equal(policy.MinimumHealthScore, active.PolicySnapshot.MinimumHealthScore);
                Assert.Equal(policy.MaximumRelationshipCoefficient,
                    active.PolicySnapshot.MaximumRelationshipCoefficient);

                await Assert.ThrowsAsync<InvalidOperationException>(() => store.CompleteAsync(
                    farm, cycle.CycleId, new SimulationTime(started.TotalHours + gestationHours - 1),
                    1));

                var completedAt = new SimulationTime(started.TotalHours + gestationHours);
                await store.CompleteAsync(farm, cycle.CycleId, completedAt, 1);

                var persisted = Assert.Single(await store.ReadByFarmAsync(farm));
                Assert.Equal(ReproductiveCycleStatus.Completed, persisted.Status);
                Assert.Equal("completed:1", persisted.OutcomeReason);
                Assert.Equal(completedAt, persisted.EndedAt.Value);
                Assert.Equal(completedAt.TotalHours + recoveryHours, persisted.NextEligibleAt.Value.TotalHours);
                Assert.Empty(await store.ReadActiveByDamAsync(farm, dam.Id));
                Assert.Equal(persisted.NextEligibleAt.Value.TotalHours,
                    (await store.ReadNextEligibleAtAsync(farm, dam.Id)).Value.TotalHours);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task AbortedGestationDoesNotCreatePostpartumRecoveryAndCannotTransitionAgain()
        {
            var path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                const string farm = "abort-farm";
                await new SqliteFarmStore(database).EnsureExistsAsync(farm, "Abort Farm", DateTimeOffset.UtcNow);
                await new SqliteBreedCatalogStore(database).EnsureDefaultsAsync(DefaultLivestockBreedCatalog.Create());
                var (dam, sire) = await AddGoatParentsAsync(database, farm);

                var profile = new ReproductionProfile("goat", ReproductiveCycleType.Gestation,
                    2500, 2000, 150 * 24, 60 * 24, 1, 3);
                var policy = CreatePolicy(profile, 7000, 6500, 60, 0.1);
                var cycle = new ReproductiveCycle(Guid.NewGuid(), dam.Id, "goat",
                    ReproductiveCycleType.Gestation, new SimulationTime(3000), 150 * 24, 1, 3, sire.Id);
                var store = new SqliteReproductiveCycleStore(database);
                await store.AppendAsync(farm, cycle, profile, policy);

                var abortedAt = new SimulationTime(3000 + 40 * 24);
                await store.AbortAsync(farm, cycle.CycleId, abortedAt, "Veterinary intervention");
                var persisted = Assert.Single(await store.ReadByFarmAsync(farm));

                Assert.Equal(ReproductiveCycleStatus.Aborted, persisted.Status);
                Assert.Equal("Veterinary intervention", persisted.OutcomeReason);
                Assert.Equal(abortedAt, persisted.EndedAt.Value);
                Assert.Null(persisted.NextEligibleAt);
                Assert.Null(await store.ReadNextEligibleAtAsync(farm, dam.Id));
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    store.AbortAsync(farm, cycle.CycleId, abortedAt, "Second abort"));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task StoreRejectsAvianCyclesAndDuplicateActiveGestationForDam()
        {
            var path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                const string farm = "constraint-farm";
                await new SqliteFarmStore(database).EnsureExistsAsync(farm, "Constraint Farm", DateTimeOffset.UtcNow);
                await new SqliteFarmStore(database).EnsureExistsAsync("other-farm", "Other Farm", DateTimeOffset.UtcNow);
                await new SqliteBreedCatalogStore(database).EnsureDefaultsAsync(DefaultLivestockBreedCatalog.Create());
                var (dam, sire) = await AddCattleParentsAsync(database, farm);
                var unknownDam = new AnimalIdentity(AnimalId.NewId(), "cattle", "angus", farm,
                    AnimalSex.Female, new SimulationTime(0), birthTimeKnown: false);
                await new SqliteAnimalRepository(database).AddAsync(unknownDam);
                var store = new SqliteReproductiveCycleStore(database);
                var started = new SimulationTime(5000);
                var cattleProfile = new ReproductionProfile("cattle", ReproductiveCycleType.Gestation,
                    3000, 2400, 283 * 24, 45 * 24, 1, 1);
                var cattlePolicy = CreatePolicy(cattleProfile, 10000, 9000, 65, 0.125);
                var first = new ReproductiveCycle(Guid.NewGuid(), dam.Id, "cattle",
                    ReproductiveCycleType.Gestation, started, 283 * 24, 1, 1, sire.Id);
                await store.AppendAsync(farm, first, cattleProfile, cattlePolicy);

                var duplicate = new ReproductiveCycle(Guid.NewGuid(), dam.Id, "cattle",
                    ReproductiveCycleType.Gestation, started, 283 * 24, 1, 1, sire.Id);
                await Assert.ThrowsAsync<SqliteException>(() =>
                    store.AppendAsync(farm, duplicate, cattleProfile, cattlePolicy));

                var mismatchedProfile = new ReproductionProfile("cattle", ReproductiveCycleType.Gestation,
                    3000, 2400, 284 * 24, 45 * 24, 1, 1);
                var mismatchedCycle = new ReproductiveCycle(Guid.NewGuid(), dam.Id, "cattle",
                    ReproductiveCycleType.Gestation, started, 283 * 24, 1, 1, sire.Id);
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    store.AppendAsync(farm, mismatchedCycle, mismatchedProfile, cattlePolicy));

                var birdProfile = new ReproductionProfile("chicken", ReproductiveCycleType.Gestation,
                    0, 0, 21 * 24, 0, 1, 1);
                var birdCycle = new ReproductiveCycle(Guid.NewGuid(), dam.Id, "chicken",
                    ReproductiveCycleType.Gestation, started, 21 * 24, 1, 1, sire.Id);
                var birdPolicy = CreatePolicy(birdProfile, 10000, 10000, 0, 1);
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    store.AppendAsync(farm, birdCycle, birdProfile, birdPolicy));

                var unknownBirthCycle = new ReproductiveCycle(Guid.NewGuid(), unknownDam.Id, "cattle",
                    ReproductiveCycleType.Gestation, started, 283 * 24, 1, 1, sire.Id);
                await Assert.ThrowsAsync<SqliteException>(() =>
                    store.AppendAsync(farm, unknownBirthCycle, cattleProfile, cattlePolicy));

                var wrongFarmCycle = new ReproductiveCycle(Guid.NewGuid(), dam.Id, "cattle",
                    ReproductiveCycleType.Gestation, started, 283 * 24, 1, 1, sire.Id);
                await Assert.ThrowsAsync<SqliteException>(() =>
                    store.AppendAsync("other-farm", wrongFarmCycle, cattleProfile, cattlePolicy));

                Assert.Single(await store.ReadActiveByDamAsync(farm, dam.Id));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        private static BreedingPolicy CreatePolicy(ReproductionProfile profile,
            long maximumFemaleAgeHours, long maximumMaleAgeHours, double minimumHealthScore,
            double maximumRelationshipCoefficient) =>
            new BreedingPolicy(profile.SpeciesCode, profile.MinimumFemaleAgeHours,
                profile.MinimumMaleAgeHours, maximumFemaleAgeHours, maximumMaleAgeHours,
                minimumHealthScore, maximumRelationshipCoefficient);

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

        private static async Task<(AnimalIdentity Dam, AnimalIdentity Sire)> AddCattleParentsAsync(
            SqliteDatabase database, string farm)
        {
            var dam = new AnimalIdentity(AnimalId.NewId(), "cattle", "angus", farm,
                AnimalSex.Female, new SimulationTime(0));
            var sire = new AnimalIdentity(AnimalId.NewId(), "cattle", "angus", farm,
                AnimalSex.Male, new SimulationTime(0));
            var repository = new SqliteAnimalRepository(database);
            await repository.AddAsync(dam);
            await repository.AddAsync(sire);
            return (dam, sire);
        }

        private static async Task<(AnimalIdentity Dam, AnimalIdentity Sire)> AddGoatParentsAsync(
            SqliteDatabase database, string farm)
        {
            var dam = new AnimalIdentity(AnimalId.NewId(), "goat", "peranakan-etawah", farm,
                AnimalSex.Female, new SimulationTime(0));
            var sire = new AnimalIdentity(AnimalId.NewId(), "goat", "peranakan-etawah", farm,
                AnimalSex.Male, new SimulationTime(0));
            var repository = new SqliteAnimalRepository(database);
            await repository.AddAsync(dam);
            await repository.AddAsync(sire);
            return (dam, sire);
        }
    }
}
