using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Resolves acquisition cost from the exact AnimalPurchase ledger entry
    /// linked to the latest ownership transfer into the selling farm.
    /// Animals without a recorded incoming transfer have zero recorded acquisition cost.
    /// </summary>
    public sealed class SqliteAnimalAcquisitionCostStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAnimalAcquisitionCostStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<decimal> GetRecordedAcquisitionCostAsync(AnimalId animalId,
            string farmId, long ownershipStartHour, string currencyCode,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (ownershipStartHour < 0) throw new ArgumentOutOfRangeException(nameof(ownershipStartHour));
            if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
                throw new ArgumentException("A three-letter currency code is required.", nameof(currencyCode));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"
                WITH latest_transfer AS (
                    SELECT transfer_id, reference_code, new_owner_farm_id
                    FROM animal_ownership_transfers
                    WHERE animal_id = $animal AND simulation_hour <= $ownershipStartHour
                    ORDER BY simulation_hour DESC, recorded_at_utc DESC, transfer_id DESC
                    LIMIT 1
                )
                SELECT t.new_owner_farm_id, f.amount_decimal, f.currency_code, f.transaction_type
                FROM latest_transfer t
                LEFT JOIN farm_finance_transactions f
                  ON f.farm_id = t.new_owner_farm_id
                 AND f.reference_code = t.reference_code";
            command.Parameters.AddWithValue("$animal", animalId.ToString());
            command.Parameters.AddWithValue("$ownershipStartHour", ownershipStartHour);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                return 0m; // Farm-born stock or initial ownership before transfer tracking.

            if (!string.Equals(reader.GetString(0), farmId.Trim(), StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "The latest recorded owner does not match the farm reporting this animal sale.");

            if (reader.IsDBNull(1) || reader.IsDBNull(2) || reader.IsDBNull(3))
                throw new InvalidOperationException(
                    "The latest ownership transfer has no matching farm finance entry; acquisition cost cannot be verified.");

            if (reader.GetInt32(3) != (int)FinanceTransactionType.AnimalPurchase)
                throw new InvalidOperationException(
                    "The ownership transfer reference does not resolve to an animal purchase transaction.");

            if (!string.Equals(reader.GetString(2), currencyCode.Trim(),
                StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    "Recorded acquisition cost currency differs from the animal sale currency.");

            decimal amount = decimal.Parse(reader.GetString(1), CultureInfo.InvariantCulture);
            if (amount <= 0m)
                throw new InvalidOperationException("Recorded animal acquisition cost must be positive.");
            return amount;
        }
    }
}