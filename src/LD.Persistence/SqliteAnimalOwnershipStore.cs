using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Tracks current animal ownership independently of immutable identity facts and
    /// appends auditable, chronological transfer history in the same transaction.
    /// </summary>
    public sealed class SqliteAnimalOwnershipStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAnimalOwnershipStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<string> GetCurrentOwnerAsync(AnimalId animalId,
            CancellationToken cancellationToken = default)
        {
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT farm_id FROM animal_current_ownership WHERE animal_id = $animal";
            command.Parameters.AddWithValue("$animal", animalId.ToString());
            var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            return result == null || result == DBNull.Value ? null : Convert.ToString(result);
        }

        public async Task<PersistedAnimalOwnershipTransfer> TransferAsync(AnimalId animalId,
            string sellerFarmId, string buyerFarmId, SimulationTime transferredAt, string referenceCode,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sellerFarmId))
                throw new ArgumentException("Seller farm ID is required.", nameof(sellerFarmId));
            if (string.IsNullOrWhiteSpace(buyerFarmId))
                throw new ArgumentException("Buyer farm ID is required.", nameof(buyerFarmId));
            if (string.Equals(sellerFarmId.Trim(), buyerFarmId.Trim(), StringComparison.Ordinal))
                throw new InvalidOperationException("Seller and buyer must be different farms.");
            if (string.IsNullOrWhiteSpace(referenceCode))
                throw new ArgumentException("Transfer reference code is required.", nameof(referenceCode));

            string seller = sellerFarmId.Trim();
            string buyer = buyerFarmId.Trim();
            string reference = referenceCode.Trim();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            string currentOwner;
            await using (var lookup = connection.CreateCommand())
            {
                lookup.Transaction = (SqliteTransaction)transaction;
                lookup.CommandText = "SELECT farm_id FROM animal_current_ownership WHERE animal_id = $animal";
                lookup.Parameters.AddWithValue("$animal", animalId.ToString());
                var result = await lookup.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                currentOwner = result == null || result == DBNull.Value ? null : Convert.ToString(result);
            }
            if (currentOwner == null)
                throw new InvalidOperationException("Animal ownership has not been registered.");
            if (!string.Equals(currentOwner, seller, StringComparison.Ordinal))
                throw new InvalidOperationException("Seller is not the current owner of this animal.");

            long latestTransferHour;
            await using (var lookup = connection.CreateCommand())
            {
                lookup.Transaction = (SqliteTransaction)transaction;
                lookup.CommandText = @"SELECT COALESCE(MAX(simulation_hour), 0)
                    FROM animal_ownership_transfers WHERE animal_id = $animal";
                lookup.Parameters.AddWithValue("$animal", animalId.ToString());
                latestTransferHour = Convert.ToInt64(await lookup.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
            }
            if (transferredAt.TotalHours < latestTransferHour)
                throw new InvalidOperationException("Ownership transfers must be chronological.");

            var transferId = Guid.NewGuid();
            await using (var insert = connection.CreateCommand())
            {
                insert.Transaction = (SqliteTransaction)transaction;
                insert.CommandText = @"INSERT INTO animal_ownership_transfers
                    (transfer_id, animal_id, previous_owner_farm_id, new_owner_farm_id,
                     simulation_hour, reference_code, recorded_at_utc)
                    VALUES ($id, $animal, $seller, $buyer, $hour, $reference, $created)";
                insert.Parameters.AddWithValue("$id", transferId.ToString("D"));
                insert.Parameters.AddWithValue("$animal", animalId.ToString());
                insert.Parameters.AddWithValue("$seller", seller);
                insert.Parameters.AddWithValue("$buyer", buyer);
                insert.Parameters.AddWithValue("$hour", transferredAt.TotalHours);
                insert.Parameters.AddWithValue("$reference", reference);
                insert.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await using (var update = connection.CreateCommand())
            {
                update.Transaction = (SqliteTransaction)transaction;
                update.CommandText = @"UPDATE animal_current_ownership SET farm_id = $buyer
                    WHERE animal_id = $animal AND farm_id = $seller";
                update.Parameters.AddWithValue("$buyer", buyer);
                update.Parameters.AddWithValue("$animal", animalId.ToString());
                update.Parameters.AddWithValue("$seller", seller);
                if (await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
                    throw new InvalidOperationException("Current ownership changed during transfer.");
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return new PersistedAnimalOwnershipTransfer(transferId, animalId, seller, buyer,
                transferredAt, reference);
        }

        public async Task<IReadOnlyList<PersistedAnimalOwnershipTransfer>> ReadHistoryAsync(
            AnimalId animalId, CancellationToken cancellationToken = default)
        {
            var records = new List<PersistedAnimalOwnershipTransfer>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT transfer_id, previous_owner_farm_id, new_owner_farm_id,
                simulation_hour, reference_code FROM animal_ownership_transfers
                WHERE animal_id = $animal ORDER BY simulation_hour, transfer_id";
            command.Parameters.AddWithValue("$animal", animalId.ToString());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                records.Add(new PersistedAnimalOwnershipTransfer(Guid.Parse(reader.GetString(0)),
                    animalId, reader.GetString(1), reader.GetString(2),
                    new SimulationTime(reader.GetInt64(3)), reader.GetString(4)));
            return records.AsReadOnly();
        }
    }
}
