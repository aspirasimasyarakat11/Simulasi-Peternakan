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
    public sealed class SqliteAvianHatchlingStoreTests
    {
        [Fact]
        public async Task HatchlingIdentityGenotypeOwnershipAndEggTransitionCommitTogether()
        {
            var path = Path.GetTempFileName();
            try
            {
                var database = new SqliteDatabase($"Data Source={path}");
                var migrationFiles = Directory.GetFiles(AppContext.BaseDirectory, "????_*.sql")
                    .OrderBy(x => x, StringComparer.Ordinal)
                    .ToArray();
                Assert.NotEmpty(migrationFiles);
                var migrations = migrationFiles.Select(file => new SqliteMigration(
                    Path.GetFileNameWithoutExtension(file), File.ReadAllText(file))).ToArray();
                await new SqliteMigrationRunner(database).ApplyAsync(migrations);

                await using (var connection = new SqliteConnection($"Data Source={path};Foreign Keys=True"))
                {
                    await connection.OpenAsync();
                    await using var seedFarm = connection.CreateCommand();
                    seedFarm.CommandText = @"INSERT INTO farms (farm_id, farm_name, created_at_utc)
                        VALUES ('farm-hatch', 'Hatch Test Farm', '2026-12-23T00:00:00Z');
                        INSERT INTO breeds (breed_id, species_code, display_name)
                        VALUES ('line-a', 'chicken', 'Test Line A')";
                    await seedFarm.ExecuteNonQueryAsync();
                }

                var damId = AnimalId.NewId();
                var sireId = AnimalId.NewId();
                var dam = new AnimalIdentity(damId, "chicken", "line-a", "farm-hatch",
                    AnimalSex.Female, new SimulationTime(0));
                var sire = new AnimalIdentity(sireId, "chicken", "line-a", "farm-hatch",
                    AnimalSex.Male, new SimulationTime(0));
                var animals = new SqliteAnimalRepository(database);
                await animals.AddAsync(dam);
                await animals.AddAsync(sire);
                await using (var ownershipConnection = new SqliteConnection($"Data Source={path};Foreign Keys=True"))
                {
                    await ownershipConnection.OpenAsync();
                    await using var seedOwnership = ownershipConnection.CreateCommand();
                    seedOwnership.CommandText = @"INSERT INTO animal_current_ownership (animal_id, farm_id)
                        VALUES ($dam, 'farm-hatch'), ($sire, 'farm-hatch')";
                    seedOwnership.Parameters.AddWithValue("$dam", damId.ToString());
                    seedOwnership.Parameters.AddWithValue("$sire", sireId.ToString());
                    await seedOwnership.ExecuteNonQueryAsync();
                }

                var genetics = new SqliteAnimalGeneticsStore(database);
                await genetics.SaveGenotypeAsync(new GenotypeProfile(damId, "chicken",
                    new[] { new LocusGenotype("comb", "R", "r") }));
                await genetics.SaveGenotypeAsync(new GenotypeProfile(sireId, "chicken",
                    new[] { new LocusGenotype("comb", "r", "r") }));

                var clutch = new AvianEggClutch(Guid.NewGuid(), damId, "chicken", new SimulationTime(0));
                var egg = new AvianEgg(Guid.NewGuid(), damId, "chicken", new SimulationTime(0));
                clutch.AddEgg(egg);
                var eggs = new SqliteAvianEggStore(database);
                await eggs.CreateClutchAsync("farm-hatch", clutch);
                await eggs.AppendEggAsync("farm-hatch", clutch.ClutchId, egg);

                egg.MarkFertilized(sireId);
                await eggs.SaveEggStateAsync("farm-hatch", egg, new SimulationTime(1));
                egg.BeginIncubation(new SimulationTime(1), 21 * 24);
                await eggs.SaveEggStateAsync("farm-hatch", egg, new SimulationTime(1));

                var hatchTime = new SimulationTime(1 + 21 * 24);
                var damGenotype = await genetics.LoadGenotypeAsync(damId);
                var sireGenotype = await genetics.LoadGenotypeAsync(sireId);
                var hatchling = new AvianHatchlingCreationService().Hatch(egg, dam, damGenotype,
                    sire, sireGenotype, "farm-hatch", "line-a", hatchTime,
                    new FixedAlleleRandomSource(0, 1));

                var hatchlingStore = new SqliteAvianHatchlingStore(database);
                await using (var rejectHatchConnection = new SqliteConnection($"Data Source={path};Foreign Keys=True"))
                {
                    await rejectHatchConnection.OpenAsync();
                    await using var rejectHatch = rejectHatchConnection.CreateCommand();
                    rejectHatch.CommandText = $@"CREATE TRIGGER test_reject_hatch_update
                        BEFORE UPDATE ON avian_eggs
                        WHEN OLD.egg_id = '{egg.EggId:D}'
                        BEGIN SELECT RAISE(ABORT, 'forced hatch transaction rollback'); END";
                    await rejectHatch.ExecuteNonQueryAsync();
                }
                await Assert.ThrowsAsync<SqliteException>(() =>
                    hatchlingStore.SaveHatchlingAsync("farm-hatch", hatchling, hatchTime));
                Assert.False(await animals.ExistsAsync(hatchling.Identity.Id));
                Assert.Null(await genetics.LoadGenotypeAsync(hatchling.Identity.Id));
                var eggAfterRejectedHatch = Assert.Single(await eggs.ReadByFarmAsync("farm-hatch"),
                    x => x.EggId == egg.EggId);
                Assert.Equal(AvianEggStatus.Incubating, eggAfterRejectedHatch.Status);

                await using (var allowHatchConnection = new SqliteConnection($"Data Source={path};Foreign Keys=True"))
                {
                    await allowHatchConnection.OpenAsync();
                    await using var dropRejectHatch = allowHatchConnection.CreateCommand();
                    dropRejectHatch.CommandText = "DROP TRIGGER test_reject_hatch_update";
                    await dropRejectHatch.ExecuteNonQueryAsync();
                }
                await hatchlingStore.SaveHatchlingAsync("farm-hatch", hatchling, hatchTime);

                var persistedAnimal = await animals.GetAsync(hatchling.Identity.Id);
                var persistedGenotype = await genetics.LoadGenotypeAsync(hatchling.Identity.Id);
                var persistedEgg = Assert.Single(await eggs.ReadByFarmAsync("farm-hatch"), x => x.EggId == egg.EggId);

                Assert.NotNull(persistedAnimal);
                Assert.Equal(damId, persistedAnimal.DamId.Value);
                Assert.Equal(sireId, persistedAnimal.SireId.Value);
                Assert.Equal(AnimalSex.Unknown, persistedAnimal.Sex);
                Assert.Equal("R", persistedGenotype.GetLocus("comb").MaternalAllele);
                Assert.Equal("r", persistedGenotype.GetLocus("comb").PaternalAllele);
                Assert.Equal(AvianEggStatus.Hatched, persistedEgg.Status);
                Assert.Equal(hatchling.Identity.Id, persistedEgg.HatchlingId.Value);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        private sealed class FixedAlleleRandomSource : IAlleleRandomSource
        {
            private readonly int[] _values;
            private int _index;
            public FixedAlleleRandomSource(params int[] values) { _values = values; }
            public int NextAlleleIndex() => _values[_index++];
        }
    }
}
