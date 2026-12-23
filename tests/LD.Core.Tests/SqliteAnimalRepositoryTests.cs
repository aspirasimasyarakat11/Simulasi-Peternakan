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
    public sealed class SqliteAnimalRepositoryTests
    {
        [Fact]
        public async Task UnknownBirthTimeAndPermanentAnimalIdRoundTripThroughSqlite()
        {
            string path = Path.GetTempFileName();
            try
            {
                string[] migrations =
                {
                    "0001_core_schema.sql", "0002_farm_feed_stock.sql", "0003_farm_finance_ledger.sql",
                    "0004_animal_production_records.sql", "0005_animal_health_history.sql",
                    "0006_animal_genetics.sql", "0007_horse_career_results.sql", "0008_building_blueprints.sql",
                    "0009_animal_ownership.sql", "0010_production_lot_inventory.sql",
                    "0011_farm_building_instances.sql", "0012_farm_staff_payroll.sql",
                    "0013_staff_assignments.sql", "0014_animal_feed_consumption_history.sql",
                    "0015_animal_feed_disappearance_history.sql", "0016_animal_treatment_cost_history.sql",
                    "0017_animal_birth_time_confidence.sql"
                };
                string schema = string.Join(Environment.NewLine, migrations.Select(name =>
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, name))));
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(schema);

                await using (var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True"))
                {
                    await connection.OpenAsync();
                    await using var seed = connection.CreateCommand();
                    seed.CommandText = @"INSERT INTO farms (farm_id, farm_name, created_at_utc)
                        VALUES ('farm-identity', 'Identity Farm', '2026-12-23T00:00:00Z');
                        INSERT INTO breeds (breed_id, species_code, display_name, evidence_status)
                        VALUES ('prototype-unassigned-cattle', 'cattle', 'Unassigned prototype breed', 'unknown');";
                    await seed.ExecuteNonQueryAsync();
                }

                AnimalId id = AnimalId.NewId();
                var animal = new AnimalIdentity(id, "cattle", "prototype-unassigned-cattle",
                    "farm-identity", AnimalSex.Unknown, new SimulationTime(0), birthTimeKnown: false);
                var repository = new SqliteAnimalRepository(database);
                await repository.AddAsync(animal);

                AnimalIdentity restored = await repository.GetAsync(id);
                Assert.NotNull(restored);
                Assert.Equal(id, restored.Id);
                Assert.Equal("cattle", restored.SpeciesCode);
                Assert.False(restored.BirthTimeKnown);
                Assert.Equal(0, restored.BirthTime.TotalHours);
                Assert.True(await repository.ExistsAsync(id));
                var farmAnimals = await repository.GetByFarmAsync("farm-identity");
                Assert.Single(farmAnimals);
                Assert.Equal(id, farmAnimals[0].Id);
                Assert.False(farmAnimals[0].BirthTimeKnown);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}