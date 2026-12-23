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
    public sealed class SqliteFeedIngredientStoreTests
    {
        [Fact]
        public async Task FeedAnalysisAndItsSourcePersistAndUpdateByFarmAndIngredient()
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
                    "0017_animal_birth_time_confidence.sql", "0018_farm_feed_ingredient_profiles.sql"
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
                        VALUES ('farm-feed-profile', 'Feed Profile Farm', '2026-12-23T00:00:00Z')";
                    await seed.ExecuteNonQueryAsync();
                }

                var store = new SqliteFeedIngredientStore(database);
                var first = new FeedIngredient("maize-silage", 0.32, 10.5, 85, 220, 3.2, 2.1, 1250m);
                var firstUpdated = new DateTimeOffset(2026, 12, 23, 3, 0, 0, TimeSpan.Zero);
                await store.UpsertAsync("farm-feed-profile", first, "IDR",
                    "Feed label batch MAIZE-2026-12", firstUpdated);

                var loaded = await store.ReadAllAsync("farm-feed-profile");
                Assert.Single(loaded);
                Assert.Equal("maize-silage", loaded[0].Ingredient.IngredientId);
                Assert.Equal(0.32, loaded[0].Ingredient.DryMatterFraction, 6);
                Assert.Equal(10.5, loaded[0].Ingredient.MetabolizableEnergyMjPerKgDm, 6);
                Assert.Equal(85, loaded[0].Ingredient.CrudeProteinGramsPerKgDm, 6);
                Assert.Equal(1250m, loaded[0].Ingredient.CostPerKgAsFed);
                Assert.Equal("IDR", loaded[0].CurrencyCode);
                Assert.Equal("Feed label batch MAIZE-2026-12", loaded[0].SourceReference);
                Assert.Equal(firstUpdated, loaded[0].UpdatedAtUtc);

                var revised = new FeedIngredient("maize-silage", 0.34, 10.8, 88, 215, 3.3, 2.2, 1325m);
                await store.UpsertAsync("farm-feed-profile", revised, "IDR",
                    "Lab report LAB-2026-448", firstUpdated.AddDays(2));
                loaded = await store.ReadAllAsync("farm-feed-profile");
                Assert.Single(loaded);
                Assert.Equal(0.34, loaded[0].Ingredient.DryMatterFraction, 6);
                Assert.Equal(1325m, loaded[0].Ingredient.CostPerKgAsFed);
                Assert.Equal("Lab report LAB-2026-448", loaded[0].SourceReference);
                Assert.Equal(firstUpdated.AddDays(2), loaded[0].UpdatedAtUtc);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}