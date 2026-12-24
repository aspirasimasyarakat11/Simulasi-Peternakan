using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Persistence;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqliteAnimalFeedFarmScopeTests
    {
        [Fact]
        public async Task ReadByAnimalAndFarmExcludesFeedChargedToPreviousOwner()
        {
            string path = Path.GetTempFileName();
            try
            {
                var migrations = Directory.GetFiles(AppContext.BaseDirectory, "00*.sql")
                    .OrderBy(file => Path.GetFileName(file), StringComparer.Ordinal)
                    .Select(File.ReadAllText);
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(string.Join(Environment.NewLine, migrations));

                await using (var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True"))
                {
                    await connection.OpenAsync();
                    await using var seed = connection.CreateCommand();
                    seed.CommandText = @"
                        INSERT INTO farms (farm_id, farm_name, created_at_utc)
                            VALUES ('farm-previous', 'Previous Farm', '2026-12-24T00:00:00Z'),
                                   ('farm-current', 'Current Farm', '2026-12-24T00:00:00Z');
                        INSERT INTO breeds (breed_id, species_code, display_name)
                            VALUES ('scope-cattle', 'cattle', 'Scope Cattle');
                        INSERT INTO animals (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
                            VALUES ('scope-animal', 'cattle', 'scope-cattle', 'farm-current', 1, 0, '2026-12-24T00:00:00Z');
                        INSERT INTO animal_feed_consumption_events
                            (feeding_event_id, farm_id, animal_id, simulation_hour, total_quantity_kg_as_fed,
                             total_cost_decimal, currency_code, reference_code, recorded_at_utc)
                            VALUES ('previous-feed', 'farm-previous', 'scope-animal', 12, 5, '200',
                                    'IDR', 'PREVIOUS-FEED', '2026-12-24T01:00:00Z'),
                                   ('current-feed', 'farm-current', 'scope-animal', 12, 4, '150',
                                    'IDR', 'CURRENT-FEED', '2026-12-24T02:00:00Z')";
                    await seed.ExecuteNonQueryAsync();
                }

                var store = new SqliteAnimalFeedConsumptionStore(database);
                var allHistory = await store.ReadByAnimalAsync("scope-animal");
                var currentOwnerHistory = await store.ReadByAnimalAndFarmAsync(
                    "scope-animal", "farm-current");

                Assert.Equal(2, allHistory.Count);
                var onlyCurrentOwnerEvent = Assert.Single(currentOwnerHistory);
                Assert.Equal("current-feed", onlyCurrentOwnerEvent.EventId);
                Assert.Equal("farm-current", onlyCurrentOwnerEvent.FarmId);
                Assert.Equal(150m, onlyCurrentOwnerEvent.TotalCost);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
