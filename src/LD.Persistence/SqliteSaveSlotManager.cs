using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Named save-slot catalog backed by complete SQLite database snapshots. Saves are
    /// written to a temporary file, integrity-checked, then atomically moved into place.
    /// Restore requires the game to stop writes and release all target database connections.
    /// </summary>
    public sealed class SqliteSaveSlotManager
    {
        private const string Extension = ".ldsave";
        private readonly SqliteDatabase _activeDatabase;
        private readonly string _saveDirectory;
        private readonly string _appVersion;

        public SqliteSaveSlotManager(SqliteDatabase activeDatabase, string saveDirectory,
            string appVersion = "0.1.0")
        {
            _activeDatabase = activeDatabase ?? throw new ArgumentNullException(nameof(activeDatabase));
            if (string.IsNullOrWhiteSpace(saveDirectory))
                throw new ArgumentException("Save directory is required.", nameof(saveDirectory));
            if (string.IsNullOrWhiteSpace(appVersion))
                throw new ArgumentException("Application version is required.", nameof(appVersion));
            _saveDirectory = Path.GetFullPath(saveDirectory);
            _appVersion = appVersion.Trim();
        }

        public async Task<SaveSlotInfo> SaveAsync(string slotId, string displayName,
            CancellationToken cancellationToken = default)
        {
            using var exclusiveLease = await _activeDatabase.Operations
                .EnterExclusiveAsync(cancellationToken).ConfigureAwait(false);
            return await SaveUnderExclusiveLeaseAsync(slotId, displayName, exclusiveLease, cancellationToken)
                .ConfigureAwait(false);
        }

        /// <summary>
        /// Creates a named snapshot while the caller holds this database's exclusive
        /// farm-operation lease. Intended for full Unity save flows that must keep the
        /// farm quiescent while pairing the SQLite snapshot with its scene sidecar.
        /// </summary>
        public async Task<SaveSlotInfo> SaveUnderExclusiveLeaseAsync(string slotId, string displayName,
            IDisposable exclusiveLease, CancellationToken cancellationToken = default)
        {
            EnsureExclusiveOperationActive(exclusiveLease);
            ValidateSlotId(slotId);
            if (string.IsNullOrWhiteSpace(displayName))
                throw new ArgumentException("Save slot display name is required.", nameof(displayName));
            if (displayName.Trim().Length > 80)
                throw new ArgumentOutOfRangeException(nameof(displayName), "Display name cannot exceed 80 characters.");

            Directory.CreateDirectory(_saveDirectory);
            string destination = GetSlotPath(slotId);
            string temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                var backup = new SqliteDatabaseBackupService(_activeDatabase);
                await backup.BackupToAsync("Data Source=" + temporary, cancellationToken).ConfigureAwait(false);
                SaveSlotInfo info = await WriteMetadataAsync(temporary, slotId.Trim(),
                    displayName.Trim(), cancellationToken).ConfigureAwait(false);
                await new SqliteDatabaseBackupService(new SqliteDatabase("Data Source=" + temporary))
                    .ValidateIntegrityAsync(cancellationToken).ConfigureAwait(false);
                if (File.Exists(destination))
                    File.Replace(temporary, destination, null);
                else
                    File.Move(temporary, destination);
                return info;
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        public async Task<SaveSlotInfo> RestoreAsync(string slotId,
            CancellationToken cancellationToken = default)
        {
            using var exclusiveLease = await _activeDatabase.Operations
                .EnterExclusiveAsync(cancellationToken).ConfigureAwait(false);
            return await RestoreUnderExclusiveLeaseAsync(slotId, exclusiveLease, cancellationToken)
                .ConfigureAwait(false);
        }

        /// <summary>
        /// Restores a named snapshot while the caller holds this database's exclusive
        /// farm-operation lease. The lease can cover subsequent scene reconstruction.
        /// </summary>
        public async Task<SaveSlotInfo> RestoreUnderExclusiveLeaseAsync(string slotId,
            IDisposable exclusiveLease, CancellationToken cancellationToken = default)
        {
            EnsureExclusiveOperationActive(exclusiveLease);
            ValidateSlotId(slotId);
            string path = GetSlotPath(slotId);
            if (!File.Exists(path))
                throw new FileNotFoundException("Save slot was not found.", path);
            SaveSlotInfo info = await ReadMetadataAsync(path, cancellationToken).ConfigureAwait(false);
            if (info == null)
                throw new InvalidDataException("Save slot metadata is missing or invalid.");
            await new SqliteDatabaseBackupService(_activeDatabase)
                .RestoreFromAsync("Data Source=" + path, cancellationToken).ConfigureAwait(false);
            return info;
        }

        public async Task<IReadOnlyList<SaveSlotInfo>> ListSlotsAsync(
            CancellationToken cancellationToken = default)
        {
            if (!Directory.Exists(_saveDirectory))
                return Array.Empty<SaveSlotInfo>();
            var slots = new List<SaveSlotInfo>();
            foreach (string path in Directory.EnumerateFiles(_saveDirectory, "*" + Extension)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    SaveSlotInfo info = await ReadMetadataAsync(path, cancellationToken).ConfigureAwait(false);
                    if (info != null) slots.Add(info);
                }
                catch (SqliteException) { }
                catch (InvalidDataException) { }
                catch (IOException) { }
            }
            return slots.AsReadOnly();
        }

        public Task DeleteAsync(string slotId) =>
            DeleteAsync(slotId, CancellationToken.None);

        public async Task DeleteAsync(string slotId, CancellationToken cancellationToken)
        {
            using var exclusiveLease = await _activeDatabase.Operations
                .EnterExclusiveAsync(cancellationToken).ConfigureAwait(false);
            ValidateSlotId(slotId);
            string path = GetSlotPath(slotId);
            if (File.Exists(path)) File.Delete(path);
        }

        private void EnsureExclusiveOperationActive(IDisposable exclusiveLease)
        {
            if (!_activeDatabase.Operations.IsActiveExclusiveLease(exclusiveLease))
                throw new InvalidOperationException("The active database's exact exclusive farm-operation lease is required.");
        }

        private async Task<SaveSlotInfo> WriteMetadataAsync(string path, string slotId,
            string displayName, CancellationToken cancellationToken)
        {
            var builder = new SqliteConnectionStringBuilder("Data Source=" + path)
            {
                ForeignKeys = true
            };
            await using var connection = new SqliteConnection(builder.ToString());
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (var create = connection.CreateCommand())
            {
                create.Transaction = (SqliteTransaction)transaction;
                create.CommandText = @"CREATE TABLE IF NOT EXISTS save_slot_metadata (
                    singleton_id INTEGER PRIMARY KEY CHECK (singleton_id = 1),
                    slot_id TEXT NOT NULL,
                    display_name TEXT NOT NULL,
                    created_at_utc TEXT NOT NULL,
                    app_version TEXT NOT NULL,
                    schema_migration_count INTEGER NOT NULL CHECK (schema_migration_count >= 0)
                )";
                await create.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            int migrationCount;
            await using (var count = connection.CreateCommand())
            {
                count.Transaction = (SqliteTransaction)transaction;
                count.CommandText = "SELECT COUNT(*) FROM schema_migrations";
                migrationCount = Convert.ToInt32(await count.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
            }
            var created = DateTimeOffset.UtcNow;
            await using (var insert = connection.CreateCommand())
            {
                insert.Transaction = (SqliteTransaction)transaction;
                insert.CommandText = @"INSERT OR REPLACE INTO save_slot_metadata
                    (singleton_id, slot_id, display_name, created_at_utc, app_version, schema_migration_count)
                    VALUES (1, $slot, $name, $created, $version, $migrations)";
                insert.Parameters.AddWithValue("$slot", slotId);
                insert.Parameters.AddWithValue("$name", displayName);
                insert.Parameters.AddWithValue("$created", created.ToString("O"));
                insert.Parameters.AddWithValue("$version", _appVersion);
                insert.Parameters.AddWithValue("$migrations", migrationCount);
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return new SaveSlotInfo(slotId, displayName, created, _appVersion, migrationCount);
        }

        private static async Task<SaveSlotInfo> ReadMetadataAsync(string path,
            CancellationToken cancellationToken)
        {
            var builder = new SqliteConnectionStringBuilder("Data Source=" + path)
            {
                ForeignKeys = true,
                Mode = SqliteOpenMode.ReadOnly
            };
            await using var connection = new SqliteConnection(builder.ToString());
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT slot_id, display_name, created_at_utc,
                app_version, schema_migration_count FROM save_slot_metadata
                WHERE singleton_id = 1";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) return null;
            return new SaveSlotInfo(reader.GetString(0), reader.GetString(1),
                DateTimeOffset.Parse(reader.GetString(2), CultureInfo.InvariantCulture),
                reader.GetString(3), reader.GetInt32(4));
        }

        private string GetSlotPath(string slotId) => Path.Combine(_saveDirectory, slotId + Extension);

        private static void ValidateSlotId(string slotId)
        {
            if (string.IsNullOrWhiteSpace(slotId) || slotId.Length > 32 ||
                slotId.Any(c => !((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') ||
                                  (c >= '0' && c <= '9') || c == '-' || c == '_')))
                throw new ArgumentException("Slot ID must contain only letters, numbers, hyphens, or underscores (max 32).", nameof(slotId));
        }
    }
}
