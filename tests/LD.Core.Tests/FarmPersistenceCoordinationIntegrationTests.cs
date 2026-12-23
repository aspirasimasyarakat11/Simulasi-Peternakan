using System;
using System.IO;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Xunit;

namespace LD.Core.Tests
{
    public sealed class FarmPersistenceCoordinationIntegrationTests
    {
        [Fact]
        public async Task SaveAndRestoreWaitForActiveFarmMutations()
        {
            string root = Path.Combine(Path.GetTempPath(), "ld-farm-coordination-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var database = new SqliteDatabase("Data Source=" + Path.Combine(root, "active.sqlite"));
                await database.InitializeAsync(@"CREATE TABLE schema_migrations (
                    migration_id TEXT PRIMARY KEY,
                    applied_at_utc TEXT NOT NULL
                )");
                var slots = new SqliteSaveSlotManager(database, Path.Combine(root, "slots"));

                var saveMutation = await database.Operations.EnterMutationAsync();
                Task<SaveSlotInfo> saveTask = slots.SaveAsync("main", "Main Farm");
                Assert.False(saveTask.IsCompleted);
                saveMutation.Dispose();
                SaveSlotInfo saved = await saveTask;
                Assert.NotNull(saved);

                var restoreMutation = await database.Operations.EnterMutationAsync();
                Task<SaveSlotInfo> restoreTask = slots.RestoreAsync("main");
                Assert.False(restoreTask.IsCompleted);
                restoreMutation.Dispose();
                SaveSlotInfo restored = await restoreTask;
                Assert.Equal(saved.SlotId, restored.SlotId);
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Fact]
        public async Task WorldClockWriteWaitsForExclusiveFarmOperation()
        {
            string root = Path.Combine(Path.GetTempPath(), "ld-clock-coordination-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var database = new SqliteDatabase("Data Source=" + Path.Combine(root, "active.sqlite"));
                await database.InitializeAsync(@"CREATE TABLE world_clock_state (
                    singleton_id INTEGER PRIMARY KEY,
                    total_simulation_hours INTEGER NOT NULL,
                    real_time_accumulator_seconds REAL NOT NULL,
                    clock_model_version INTEGER NOT NULL,
                    speed_multiplier REAL NOT NULL,
                    saved_at_utc TEXT NOT NULL
                )");
                var store = new SqliteWorldClockStore(database);
                var exclusive = await database.Operations.EnterExclusiveAsync();
                Task saveTask = store.SaveAsync(new WorldClockSnapshot(
                    new SimulationTime(12), 0.25, 1.0, DateTimeOffset.UtcNow));
                Assert.False(saveTask.IsCompleted);
                exclusive.Dispose();
                await saveTask;
                Assert.Equal(12, (await store.LoadAsync()).CurrentTime.TotalHours);
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }
    }
}
