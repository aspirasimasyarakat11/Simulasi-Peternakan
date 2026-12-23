using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>Creates SQLite connections and initializes the supplied, versioned schema.</summary>
    public sealed class SqliteDatabase
    {
        private readonly string _connectionString;

        /// <summary>Shared gate for all persistent operations using this database instance.</summary>
        public FarmPersistenceCoordinator Operations { get; }

        public SqliteDatabase(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("SQLite connection string is required.", nameof(connectionString));
            var builder = new SqliteConnectionStringBuilder(connectionString) { ForeignKeys = true };
            _connectionString = builder.ToString();
            Operations = new FarmPersistenceCoordinator();
        }

        public async Task InitializeAsync(string schemaSql, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(schemaSql))
                throw new ArgumentException("Schema SQL is required.", nameof(schemaSql));
            await using var connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = schemaSql;
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        internal async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
        {
            var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            return connection;
        }
    }
}
