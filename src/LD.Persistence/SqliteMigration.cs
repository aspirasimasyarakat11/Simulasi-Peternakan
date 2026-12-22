using System;
using System.Security.Cryptography;
using System.Text;

namespace LivestockDynasty.Persistence
{
    /// <summary>An immutable, checksummed SQLite schema migration.</summary>
    public sealed class SqliteMigration
    {
        public string MigrationId { get; }
        public string Sql { get; }
        public string Checksum { get; }

        public SqliteMigration(string migrationId, string sql)
        {
            if (string.IsNullOrWhiteSpace(migrationId))
                throw new ArgumentException("Migration ID is required.", nameof(migrationId));
            if (string.IsNullOrWhiteSpace(sql))
                throw new ArgumentException("Migration SQL is required.", nameof(sql));
            MigrationId = migrationId.Trim();
            Sql = sql;
            using (var sha = SHA256.Create())
                Checksum = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(sql)))
                    .Replace("-", string.Empty);
        }
    }
}
