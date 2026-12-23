using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>Creates the single-player farm record idempotently.</summary>
    public sealed class SqliteFarmStore
    {
        private readonly SqliteDatabase _database;

        public SqliteFarmStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task EnsureExistsAsync(string farmId, string farmName,
            DateTimeOffset createdAtUtc, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (string.IsNullOrWhiteSpace(farmName))
                throw new ArgumentException("Farm name is required.", nameof(farmName));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT OR IGNORE INTO farms
                (farm_id, farm_name, created_at_utc)
                VALUES ($id, $name, $created)";
            command.Parameters.AddWithValue("$id", farmId.Trim());
            command.Parameters.AddWithValue("$name", farmName.Trim());
            command.Parameters.AddWithValue("$created", createdAtUtc.ToUniversalTime().ToString("O"));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}