using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// SQLite online backup and restore for the complete database file. Restore must
    /// only run while the game has exclusive access to the target save database.
    /// </summary>
    public sealed class SqliteDatabaseBackupService
    {
        private readonly SqliteDatabase _database;

        public SqliteDatabaseBackupService(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task BackupToAsync(string destinationConnectionString,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(destinationConnectionString))
                throw new ArgumentException("Destination connection string is required.", nameof(destinationConnectionString));

            var builder = new SqliteConnectionStringBuilder(destinationConnectionString)
            {
                ForeignKeys = true
            };
            using var exclusiveAccess = await _database.EnterExclusiveAccessAsync(cancellationToken)
                .ConfigureAwait(false);
            await using var source = await _database.OpenConnectionForExclusiveAccessAsync(
                exclusiveAccess, cancellationToken).ConfigureAwait(false);
            await using var destination = new SqliteConnection(builder.ToString());
            await destination.OpenAsync(cancellationToken).ConfigureAwait(false);
            await ValidateConnectionAsync(source, cancellationToken).ConfigureAwait(false);
            source.BackupDatabase(destination);
            await ValidateConnectionAsync(destination, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Replaces the target database with a validated backup. Call only after the
        /// application has stopped writes and released all other connections to the target.
        /// </summary>
        public async Task RestoreFromAsync(string backupConnectionString,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(backupConnectionString))
                throw new ArgumentException("Backup connection string is required.", nameof(backupConnectionString));

            using var exclusiveAccess = await _database.EnterExclusiveAccessAsync(cancellationToken)
                .ConfigureAwait(false);
            var builder = new SqliteConnectionStringBuilder(backupConnectionString)
            {
                ForeignKeys = true,
                Mode = SqliteOpenMode.ReadOnly
            };
            await using var source = new SqliteConnection(builder.ToString());
            await source.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var destination = await _database.OpenConnectionForExclusiveAccessAsync(
                exclusiveAccess, cancellationToken).ConfigureAwait(false);
            await ValidateConnectionAsync(source, cancellationToken).ConfigureAwait(false);
            source.BackupDatabase(destination);
            await ValidateConnectionAsync(destination, cancellationToken).ConfigureAwait(false);
        }

        public async Task ValidateIntegrityAsync(CancellationToken cancellationToken = default)
        {
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await ValidateConnectionAsync(connection, cancellationToken).ConfigureAwait(false);
        }

        private static async Task ValidateConnectionAsync(SqliteConnection connection,
            CancellationToken cancellationToken)
        {
            await using (var integrity = connection.CreateCommand())
            {
                integrity.CommandText = "PRAGMA integrity_check";
                var result = Convert.ToString(await integrity.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
                if (!string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("SQLite integrity check failed: " + result);
            }

            await using (var foreignKeys = connection.CreateCommand())
            {
                foreignKeys.CommandText = "PRAGMA foreign_key_check";
                await using var reader = await foreignKeys.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    throw new InvalidOperationException("SQLite foreign-key validation failed.");
            }
        }
    }
}
