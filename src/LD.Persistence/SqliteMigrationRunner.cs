using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Applies ordered SQLite migrations exactly once and detects edits to already-applied SQL.
    /// Each migration and its checksum record are committed in the same transaction.
    /// </summary>
    public sealed class SqliteMigrationRunner
    {
        private readonly SqliteDatabase _database;

        public SqliteMigrationRunner(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<IReadOnlyList<string>> ApplyAsync(
            IEnumerable<SqliteMigration> migrations,
            CancellationToken cancellationToken = default)
        {
            if (migrations == null) throw new ArgumentNullException(nameof(migrations));
            var supplied = migrations.ToArray();
            if (supplied.Any(x => x == null))
                throw new ArgumentException("Migration collection cannot contain null entries.", nameof(migrations));
            var ordered = supplied.OrderBy(x => x.MigrationId, StringComparer.Ordinal).ToArray();
            if (ordered.Select(x => x.MigrationId).Distinct(StringComparer.Ordinal).Count() != ordered.Length)
                throw new ArgumentException("Migration IDs must be unique.", nameof(migrations));

            var appliedNow = new List<string>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using (var bootstrap = connection.CreateCommand())
            {
                bootstrap.CommandText = @"CREATE TABLE IF NOT EXISTS schema_migrations (
                    migration_id TEXT PRIMARY KEY,
                    applied_at_utc TEXT NOT NULL,
                    checksum TEXT NOT NULL
                )";
                await bootstrap.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            foreach (var migration in ordered)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await using var transaction = connection.BeginTransaction();
                string existingChecksum = null;
                await using (var lookup = connection.CreateCommand())
                {
                    lookup.Transaction = transaction;
                    lookup.CommandText = "SELECT checksum FROM schema_migrations WHERE migration_id = $id";
                    lookup.Parameters.AddWithValue("$id", migration.MigrationId);
                    var value = await lookup.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                    if (value != null && value != DBNull.Value) existingChecksum = Convert.ToString(value);
                }

                if (existingChecksum != null)
                {
                    if (!string.Equals(existingChecksum, migration.Checksum, StringComparison.Ordinal))
                        throw new InvalidOperationException(
                            $"Applied migration '{migration.MigrationId}' has changed. Add a new migration instead of editing it.");
                    await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                    continue;
                }

                await using (var execute = connection.CreateCommand())
                {
                    execute.Transaction = transaction;
                    execute.CommandText = migration.Sql;
                    await execute.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }
                await using (var record = connection.CreateCommand())
                {
                    record.Transaction = transaction;
                    record.CommandText = @"INSERT INTO schema_migrations
                        (migration_id, applied_at_utc, checksum)
                        VALUES ($id, $applied, $checksum)";
                    record.Parameters.AddWithValue("$id", migration.MigrationId);
                    record.Parameters.AddWithValue("$applied", DateTimeOffset.UtcNow.ToString("O"));
                    record.Parameters.AddWithValue("$checksum", migration.Checksum);
                    await record.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                appliedNow.Add(migration.MigrationId);
            }

            return appliedNow.AsReadOnly();
        }
    }
}
