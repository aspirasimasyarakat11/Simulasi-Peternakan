using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Persistence;
using Xunit;

namespace LivestockDynasty.Core.Tests
{
    public sealed class SqliteDatabaseExclusiveAccessTests
    {
        [Fact]
        public async Task NewConnectionsWaitUntilExclusiveLeaseIsReleased()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync("CREATE TABLE gate_probe (value TEXT NOT NULL);");

                using var exclusive = await database.EnterExclusiveAccessAsync();
                Task<Microsoft.Data.Sqlite.SqliteConnection> pending = database.OpenConnectionAsync(CancellationToken.None);
                await Task.Delay(75);
                Assert.False(pending.IsCompleted);

                exclusive.Dispose();
                await using var connection = await pending;
                Assert.NotNull(connection);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task CancelledExclusiveWaitReopensConnectionGate()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync("CREATE TABLE gate_probe (value TEXT NOT NULL);");
                var heldConnection = await database.OpenConnectionAsync(CancellationToken.None);
                using var cancellation = new CancellationTokenSource();

                Task<SqliteDatabase.ExclusiveAccessLease> exclusive =
                    database.EnterExclusiveAccessAsync(cancellation.Token);
                await Task.Delay(75);
                Assert.False(exclusive.IsCompleted);
                cancellation.Cancel();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => exclusive);

                await using var reopened = await database.OpenConnectionAsync(CancellationToken.None);
                Assert.NotNull(reopened);
                await heldConnection.DisposeAsync();
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task BackupWaitsForEveryRegisteredApplicationConnectionToClose()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            string backupPath = path + ".backup";
            try
            {
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(@"CREATE TABLE backup_probe (value TEXT NOT NULL);
                    INSERT INTO backup_probe (value) VALUES ('snapshot');");
                var heldConnection = await database.OpenConnectionAsync(CancellationToken.None);

                Task backup = new SqliteDatabaseBackupService(database)
                    .BackupToAsync("Data Source=" + backupPath);
                await Task.Delay(75);
                Assert.False(backup.IsCompleted);

                await heldConnection.DisposeAsync();
                await backup;
                Assert.True(File.Exists(backupPath));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(backupPath)) File.Delete(backupPath);
            }
        }

        [Fact]
        public async Task RestoreWaitsForEveryRegisteredApplicationConnectionToClose()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            string saveDirectory = Path.Combine(Path.GetTempPath(), "LivestockDynasty-" + Guid.NewGuid().ToString("N"));
            try
            {
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(@"CREATE TABLE schema_migrations (migration_id TEXT PRIMARY KEY);
                    INSERT INTO schema_migrations (migration_id) VALUES ('test-schema');
                    CREATE TABLE restore_probe (value TEXT NOT NULL);
                    INSERT INTO restore_probe (value) VALUES ('saved-generation');");
                var slots = new SqliteSaveSlotManager(database, saveDirectory);
                await slots.SaveAsync("main", "Main Farm");

                await using (var update = await database.OpenConnectionAsync(CancellationToken.None))
                await using (var command = update.CreateCommand())
                {
                    command.CommandText = "UPDATE restore_probe SET value='unsaved-generation'";
                    await command.ExecuteNonQueryAsync();
                }

                var heldConnection = await database.OpenConnectionAsync(CancellationToken.None);
                Task<SaveSlotInfo> restore = slots.RestoreAsync("main");
                await Task.Delay(75);
                Assert.False(restore.IsCompleted);

                await heldConnection.DisposeAsync();
                SaveSlotInfo restored = await restore;
                Assert.Equal("main", restored.SlotId);

                await using var verification = await database.OpenConnectionAsync(CancellationToken.None);
                await using var read = verification.CreateCommand();
                read.CommandText = "SELECT value FROM restore_probe";
                Assert.Equal("saved-generation", await read.ExecuteScalarAsync());
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
                if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
            }
        }
    }
}
