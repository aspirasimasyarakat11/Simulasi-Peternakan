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
                                    'IDR', 'CURRENT-FEED', '2026-12-24T02:00:00Z');
                        INSERT INTO animal_feed_disappearance_events
                            (disappearance_event_id, farm_id, animal_id, simulation_hour,
                             total_offered_kg_as_fed, total_refused_kg_as_fed, total_spilled_kg_as_fed,
                             total_apparent_disappearance_kg_as_fed, total_apparent_dry_matter_disappearance_kg,
                             total_crude_protein_disappeared_grams, total_metabolizable_energy_disappeared_mj,
                             all_losses_measured, reference_code, recorded_at_utc)
                            VALUES ('previous-loss', 'farm-previous', 'scope-animal', 12, 5, 0, 0, 5, 4,
                                    500, 40, 1, 'PREVIOUS-LOSS', '2026-12-24T01:30:00Z'),
                                   ('current-loss', 'farm-current', 'scope-animal', 12, 4, 0, 0, 4, 3.2,
                                    400, 32, 1, 'CURRENT-LOSS', '2026-12-24T02:30:00Z')";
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

                var allDisappearance = await new SqliteAnimalFeedDisappearanceStore(database)
                    .ReadByAnimalAsync("scope-animal");
                var currentOwnerDisappearance = await new SqliteAnimalFeedDisappearanceStore(database)
                    .ReadByAnimalAndFarmAsync("scope-animal", "farm-current");
                Assert.Equal(2, allDisappearance.Count);
                var onlyCurrentOwnerLoss = Assert.Single(currentOwnerDisappearance);
                Assert.Equal("current-loss", onlyCurrentOwnerLoss.EventId);
                Assert.Equal("farm-current", onlyCurrentOwnerLoss.FarmId);
                Assert.Equal(3.2, onlyCurrentOwnerLoss.TotalApparentDryMatterDisappearanceKg, 6);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
