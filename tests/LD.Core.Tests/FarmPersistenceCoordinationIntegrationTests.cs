using System;
using System.IO;
using System.Threading.Tasks;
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

                using (var exclusiveLease = await database.Operations.EnterExclusiveAsync())
                {
                    SaveSlotInfo pairedSave = await slots.SaveUnderExclusiveLeaseAsync("paired", "Paired Scene", exclusiveLease);
                    Assert.Equal("paired", pairedSave.SlotId);
                    SaveSlotInfo pairedRestore = await slots.RestoreUnderExclusiveLeaseAsync("paired", exclusiveLease);
                    Assert.Equal("paired", pairedRestore.SlotId);
                }
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Fact]
        public async Task SaveUnderExclusiveLeaseRejectsCallsWithoutActiveLease()
        {
            string root = Path.Combine(Path.GetTempPath(), "ld-farm-coordination-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var database = new SqliteDatabase("Data Source=" + Path.Combine(root, "active.sqlite"));
                var slots = new SqliteSaveSlotManager(database, Path.Combine(root, "slots"));
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    slots.SaveUnderExclusiveLeaseAsync("main", "Main Farm", null));
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    slots.RestoreUnderExclusiveLeaseAsync("main", null));

                var otherDatabase = new SqliteDatabase("Data Source=" + Path.Combine(root, "other.sqlite"));
                using (var foreignLease = await otherDatabase.Operations.EnterExclusiveAsync())
                {
                    await Assert.ThrowsAsync<InvalidOperationException>(() =>
                        slots.SaveUnderExclusiveLeaseAsync("main", "Main Farm", foreignLease));
                    await Assert.ThrowsAsync<InvalidOperationException>(() =>
                        slots.RestoreUnderExclusiveLeaseAsync("main", foreignLease));
                }
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }


        [Fact]
        public async Task DeleteWaitsForActiveFarmMutations()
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
                await slots.SaveAsync("main", "Main Farm");

                var mutationLease = await database.Operations.EnterMutationAsync();
                Task deleteTask = slots.DeleteAsync("main");
                Assert.False(deleteTask.IsCompleted);
                mutationLease.Dispose();
                await deleteTask;
                Assert.Empty(await slots.ListSlotsAsync());
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Fact]
        public async Task ExpiredExclusiveLeaseCannotBeReusedForSnapshotOperations()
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
                var expiredLease = await database.Operations.EnterExclusiveAsync();
                expiredLease.Dispose();

                using (await database.Operations.EnterExclusiveAsync())
                {
                    await Assert.ThrowsAsync<InvalidOperationException>(() =>
                        slots.SaveUnderExclusiveLeaseAsync("main", "Main Farm", expiredLease));
                    await Assert.ThrowsAsync<InvalidOperationException>(() =>
                        slots.RestoreUnderExclusiveLeaseAsync("main", expiredLease));
                }
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

    }
}
