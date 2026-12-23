using System;
using System.IO;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqliteStaffFeedingOperationTests
    {
        [Fact]
        public async Task StaffFeedingIsRecordedAtomicallyAndConsumesElapsedCapacity()
        {
            string path = Path.GetTempFileName();
            try
            {
                var names = new[] {
                    "0001_core_schema.sql","0002_farm_feed_stock.sql","0003_farm_finance_ledger.sql",
                    "0004_animal_production_records.sql","0005_animal_health_history.sql","0006_animal_genetics.sql",
                    "0007_horse_career_results.sql","0008_building_blueprints.sql","0009_animal_ownership.sql",
                    "0010_production_lot_inventory.sql","0011_farm_building_instances.sql","0012_farm_staff_payroll.sql",
                    "0013_staff_assignments.sql","0014_animal_feed_consumption_history.sql",
                    "0015_animal_feed_disappearance_history.sql","0016_animal_treatment_cost_history.sql",
                    "0017_animal_birth_time_confidence.sql","0018_farm_feed_ingredient_profiles.sql",
                    "0019_prototype_scene_buildings.sql","0020_staff_task_work.sql"
                };
                string migrations = string.Join(Environment.NewLine, Array.ConvertAll(names,
                    name => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, name))));
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(migrations);
                await using (var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True"))
                {
                    await connection.OpenAsync();
                    await using var seed = connection.CreateCommand();
                    seed.CommandText = @"INSERT INTO farms (farm_id, farm_name, created_at_utc)
                        VALUES ('farm-staff-feed', 'Staff Feed Farm', '2026-12-23T00:00:00Z');
                        INSERT INTO breeds (breed_id, species_code, display_name)
                        VALUES ('breed-staff-feed', 'cattle', 'Test Cattle');
                        INSERT INTO animals (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
                        VALUES ('animal-staff-feed', 'cattle', 'breed-staff-feed', 'farm-staff-feed', 1, 0, '2026-12-23T00:00:00Z');
                        INSERT INTO animal_current_ownership (animal_id, farm_id)
                        VALUES ('animal-staff-feed', 'farm-staff-feed');";
                    await seed.ExecuteNonQueryAsync();
                }

                var staffStore = new SqliteFarmStaffStore(database);
                Guid staffId = await staffStore.HireAsync("farm-staff-feed", "Ayu", "animal_care",
                    100, 100m, 0);
                var assignments = new SqliteFarmStaffAssignmentStore(database);
                Guid assignmentId = await assignments.AssignAsync(staffId, "farm-staff-feed",
                    "feeding", 0, speciesCode: "cattle");
                var finance = new SqliteFarmFinanceStore(database);
                await finance.AppendAsync("farm-staff-feed",
                    new FarmFinanceLedger("IDR", 10000m, new SimulationTime(0)).Transactions[0]);
                var inventory = new SqliteFeedInventoryStore(database);
                await inventory.ReceiveAsync("farm-staff-feed", "hay", 10);
                var ingredient = new FeedIngredient("hay", 0.9, 8, 100, 300, 5, 2, 100m);
                var settlement = new SqliteFeedConsumptionSettlementStore(database);

                var first = await settlement.RecordFeedingAsync("farm-staff-feed", "animal-staff-feed",
                    new SimulationTime(2), new[] { new RationLine(ingredient, 1) }, "IDR",
                    "staff-feed-001", DateTimeOffset.UtcNow, staffAssignmentId: assignmentId,
                    staffBaseWorkUnitsPerHour: 1);
                Assert.Equal(100m, first.TotalCost);

                await settlement.RecordFeedingAsync("farm-staff-feed", "animal-staff-feed",
                    new SimulationTime(2), new[] { new RationLine(ingredient, 1) }, "IDR",
                    "staff-feed-002", DateTimeOffset.UtcNow, staffAssignmentId: assignmentId,
                    staffBaseWorkUnitsPerHour: 1);

                await Assert.ThrowsAsync<InvalidOperationException>(() => settlement.RecordFeedingAsync(
                    "farm-staff-feed", "animal-staff-feed", new SimulationTime(2),
                    new[] { new RationLine(ingredient, 1) }, "IDR", "staff-feed-over-capacity",
                    DateTimeOffset.UtcNow, staffAssignmentId: assignmentId, staffBaseWorkUnitsPerHour: 1));

                Assert.Equal(8, await inventory.GetAvailableAsync("farm-staff-feed", "hay"), 6);
                Assert.Equal(9800m, await finance.GetBalanceAsync("farm-staff-feed"));
                await using var verify = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
                await verify.OpenAsync();
                await using var count = verify.CreateCommand();
                count.CommandText = "SELECT COUNT(*) FROM farm_staff_task_work WHERE assignment_id = $id";
                count.Parameters.AddWithValue("$id", assignmentId.ToString("D"));
                Assert.Equal(2L, (long)await count.ExecuteScalarAsync());
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }
    }
}
