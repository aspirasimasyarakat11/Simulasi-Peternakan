using System;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Species;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Seeds the sourced breed/line identities required by the animal table's
    /// (breed_id, species_code) foreign key. Partial evidence status is deliberate:
    /// catalogue inclusion does not mean all quantitative traits are verified.
    /// </summary>
    public sealed class SqliteBreedCatalogStore
    {
        private readonly SqliteDatabase _database;

        public SqliteBreedCatalogStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<int> EnsureDefaultsAsync(LivestockBreedCatalog catalog,
            CancellationToken cancellationToken = default)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            await using var connection = await _database.OpenConnectionAsync(cancellationToken)
                .ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken)
                .ConfigureAwait(false);

            int inserted = 0;
            foreach (var breed in catalog.All)
            {
                await using var command = connection.CreateCommand();
                command.Transaction = (SqliteTransaction)transaction;
                command.CommandText = @"INSERT OR IGNORE INTO breeds
                    (breed_id, species_code, display_name, evidence_status)
                    VALUES ($id, $species, $name, 'partial')";
                command.Parameters.AddWithValue("$id", breed.BreedId);
                command.Parameters.AddWithValue("$species", breed.SpeciesCode);
                command.Parameters.AddWithValue("$name", breed.DisplayName);
                inserted += await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return inserted;
        }
    }
}
