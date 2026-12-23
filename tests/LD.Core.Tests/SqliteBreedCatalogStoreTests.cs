using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqliteBreedCatalogStoreTests
    {
        [Fact]
        public async Task SourcedBreedCatalogSeedsOnceAndAllowsAnimalRegistrationAcrossSpecies()
        {
            var path = Path.GetTempFileName();
            try
            {
                var database = new SqliteDatabase($"Data Source={path}");
                var migrationFiles = Directory.GetFiles(AppContext.BaseDirectory, "????_*.sql")
                    .OrderBy(x => x, StringComparer.Ordinal).ToArray();
                Assert.NotEmpty(migrationFiles);
                var migrations = migrationFiles.Select(file => new SqliteMigration(
                    Path.GetFileNameWithoutExtension(file), File.ReadAllText(file))).ToArray();
                await new SqliteMigrationRunner(database).ApplyAsync(migrations);
                await new SqliteFarmStore(database).EnsureExistsAsync("breed-farm",
                    "Breed Catalog Test Farm", DateTimeOffset.UtcNow);

                var catalog = DefaultLivestockBreedCatalog.Create();
                var store = new SqliteBreedCatalogStore(database);
                Assert.Equal(catalog.Count, await store.EnsureDefaultsAsync(catalog));
                Assert.Equal(0, await store.EnsureDefaultsAsync(catalog));

                var animals = new SqliteAnimalRepository(database);
                var ross = new AnimalIdentity(AnimalId.NewId(), "chicken", "ross-308",
                    "breed-farm", AnimalSex.Male, new SimulationTime(0));
                var baliDuck = new AnimalIdentity(AnimalId.NewId(), "duck", "bali-local-duck",
                    "breed-farm", AnimalSex.Female, new SimulationTime(0));
                var baliPig = new AnimalIdentity(AnimalId.NewId(), "pig", "bali-local",
                    "breed-farm", AnimalSex.Female, new SimulationTime(0));

                await animals.AddAsync(ross);
                await animals.AddAsync(baliDuck);
                await animals.AddAsync(baliPig);

                Assert.Equal("ross-308", (await animals.GetAsync(ross.Id)).BreedId);
                Assert.Equal("bali-local-duck", (await animals.GetAsync(baliDuck.Id)).BreedId);
                Assert.Equal("bali-local", (await animals.GetAsync(baliPig.Id)).BreedId);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
