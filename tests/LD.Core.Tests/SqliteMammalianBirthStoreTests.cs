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
    public sealed class SqliteMammalianBirthStoreTests
    {
        [Fact]
        public async Task DeliveryAtomicallyPersistsOffspringParentageGenotypesAndCompletedGestation()
        {
            var path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                const string farm = "birth-farm";
                await new SqliteFarmStore(database).EnsureExistsAsync(farm, "Birth Farm", DateTimeOffset.UtcNow);
                await new SqliteBreedCatalogStore(database).EnsureDefaultsAsync(DefaultLivestockBreedCatalog.Create());
                var (dam, sire) = await AddCattleParentsAsync(database, farm, includeSireGenotype: true);
                var profile = CattleProfile();
                var cycle = CreateCycle(dam, sire, profile, 100);
                var cycles = new SqliteReproductiveCycleStore(database);
                await cycles.AppendAsync(farm, cycle, profile, CattlePolicy(profile));

                var deliveredAt = cycle.DueAt;
                var birth = await new SqliteMammalianBirthStore(database).DeliverAsync(
                    farm, cycle.CycleId, "bali",
                    new[] { AnimalSex.Female, AnimalSex.Male }, deliveredAt,
                    new SeededAlleleRandomSource(1234));

                Assert.Equal(2, birth.Offspring.Count);
                Assert.Equal(2, birth.OffspringGenotypes.Count);
                var animals = new SqliteAnimalRepository(database);
                var persistedAnimals = await animals.GetByFarmAsync(farm);
                Assert.Equal(4, persistedAnimals.Count);
                for (int i = 0; i < birth.Offspring.Count; i++)
                {
                    var offspring = await animals.GetAsync(birth.Offspring[i].Id);
                    Assert.NotNull(offspring);
                    Assert.Equal(dam.Id, offspring.DamId.Value);
                    Assert.Equal(sire.Id, offspring.SireId.Value);
                    Assert.Equal(deliveredAt, offspring.BirthTime);
                    Assert.True(offspring.BirthTimeKnown);
                    Assert.Equal(i == 0 ? AnimalSex.Female : AnimalSex.Male, offspring.Sex);

                    var genotype = await new SqliteAnimalGeneticsStore(database).LoadGenotypeAsync(offspring.Id);
                    Assert.NotNull(genotype);
                    Assert.Equal(offspring.Id, genotype.AnimalId);
                    Assert.Equal("cattle", genotype.SpeciesCode);
                    Assert.Equal(2, genotype.Loci.Count);
                }

                var persistedCycle = Assert.Single(await cycles.ReadByFarmAsync(farm));
                Assert.Equal(ReproductiveCycleStatus.Completed, persistedCycle.Status);
                Assert.Equal("completed:2", persistedCycle.OutcomeReason);
                Assert.Equal(deliveredAt.TotalHours + profile.RecoveryHours,
                    persistedCycle.NextEligibleAt.Value.TotalHours);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task MissingParentGenotypeDoesNotCreateOffspringOrCompleteCycle()
        {
            var path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                const string farm = "missing-genotype-farm";
                await new SqliteFarmStore(database).EnsureExistsAsync(farm, "Missing Genotype Farm", DateTimeOffset.UtcNow);
                await new SqliteBreedCatalogStore(database).EnsureDefaultsAsync(DefaultLivestockBreedCatalog.Create());
                var (dam, sire) = await AddCattleParentsAsync(database, farm, includeSireGenotype: false);
                var profile = CattleProfile();
                var cycle = CreateCycle(dam, sire, profile, 0);
                var cycles = new SqliteReproductiveCycleStore(database);
                await cycles.AppendAsync(farm, cycle, profile, CattlePolicy(profile));

                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new SqliteMammalianBirthStore(database).DeliverAsync(farm, cycle.CycleId,
                        "bali", new[] { AnimalSex.Female }, cycle.DueAt,
                        new SeededAlleleRandomSource(7)));

                Assert.Equal(2, (await new SqliteAnimalRepository(database).GetByFarmAsync(farm)).Count);
                Assert.Equal(ReproductiveCycleStatus.InProgress,
                    Assert.Single(await cycles.ReadByFarmAsync(farm)).Status);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task MidDeliveryInsertFailureRollsBackEveryOffspringGenotypeAndCycleTransition()
        {
            var path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                const string farm = "rollback-birth-farm";
                await new SqliteFarmStore(database).EnsureExistsAsync(farm, "Rollback Birth Farm", DateTimeOffset.UtcNow);
                await new SqliteBreedCatalogStore(database).EnsureDefaultsAsync(DefaultLivestockBreedCatalog.Create());
                var (dam, sire) = await AddCattleParentsAsync(database, farm, includeSireGenotype: true);
                var profile = CattleProfile();
                var cycle = CreateCycle(dam, sire, profile, 0);
                var cycles = new SqliteReproductiveCycleStore(database);
                await cycles.AppendAsync(farm, cycle, profile, CattlePolicy(profile));

                await using (var connection = new SqliteConnection($"Data Source={path}"))
                {
                    await connection.OpenAsync();
                    await using var trigger = connection.CreateCommand();
                    trigger.CommandText = $@"CREATE TRIGGER fail_second_calf
                        BEFORE INSERT ON animals
                        WHEN NEW.dam_id = '{dam.Id}' AND NEW.sex = 2
                        BEGIN SELECT RAISE(ABORT, 'simulated second-offspring failure'); END";
                    await trigger.ExecuteNonQueryAsync();
                }

                await Assert.ThrowsAsync<SqliteException>(() =>
                    new SqliteMammalianBirthStore(database).DeliverAsync(farm, cycle.CycleId,
                        "bali", new[] { AnimalSex.Female, AnimalSex.Male }, cycle.DueAt,
                        new SeededAlleleRandomSource(99)));

                Assert.Equal(2, (await new SqliteAnimalRepository(database).GetByFarmAsync(farm)).Count);
                Assert.Equal(ReproductiveCycleStatus.InProgress,
                    Assert.Single(await cycles.ReadByFarmAsync(farm)).Status);
                await using (var connection = new SqliteConnection($"Data Source={path}"))
                {
                    await connection.OpenAsync();
                    await using var count = connection.CreateCommand();
                    count.CommandText = "SELECT COUNT(*) FROM animal_genotype_loci";
                    Assert.Equal(4L, (long)await count.ExecuteScalarAsync());
                }
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        private static ReproductionProfile CattleProfile() =>
            new ReproductionProfile("cattle", ReproductiveCycleType.Gestation,
                0, 0, 283 * 24, 45 * 24, 1, 2);

        private static BreedingPolicy CattlePolicy(ReproductionProfile profile) =>
            new BreedingPolicy("cattle", profile.MinimumFemaleAgeHours,
                profile.MinimumMaleAgeHours, 10000, 10000, 0, 1);

        private static ReproductiveCycle CreateCycle(AnimalIdentity dam, AnimalIdentity sire,
            ReproductionProfile profile, long startHour) =>
            new ReproductiveCycle(Guid.NewGuid(), dam.Id, "cattle",
                ReproductiveCycleType.Gestation, new SimulationTime(startHour),
                profile.DurationHours, profile.ExpectedOffspringMinimum,
                profile.ExpectedOffspringMaximum, sire.Id);

        private static async Task<(AnimalIdentity Dam, AnimalIdentity Sire)> AddCattleParentsAsync(
            SqliteDatabase database, string farm, bool includeSireGenotype)
        {
            var dam = new AnimalIdentity(AnimalId.NewId(), "cattle", "bali", farm,
                AnimalSex.Female, new SimulationTime(0));
            var sire = new AnimalIdentity(AnimalId.NewId(), "cattle", "bali", farm,
                AnimalSex.Male, new SimulationTime(0));
            var animals = new SqliteAnimalRepository(database);
            await animals.AddAsync(dam);
            await animals.AddAsync(sire);
            var genetics = new SqliteAnimalGeneticsStore(database);
            await genetics.SaveGenotypeAsync(Genotype(dam));
            if (includeSireGenotype)
                await genetics.SaveGenotypeAsync(Genotype(sire));
            return (dam, sire);
        }

        private static GenotypeProfile Genotype(AnimalIdentity animal) =>
            new GenotypeProfile(animal.Id, animal.SpeciesCode, new[]
            {
                new LocusGenotype("coat", "black", "red"),
                new LocusGenotype("horn", "polled", "horned")
            });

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
