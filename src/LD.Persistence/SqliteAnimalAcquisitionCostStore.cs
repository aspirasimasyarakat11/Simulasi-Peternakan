using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Resolves the seller's acquisition cost from the exact AnimalPurchase ledger
    /// entry linked to the latest ownership transfer into that farm.
    /// Animals with no recorded incoming transfer (for example, farm-born stock)
    /// have a recorded acquisition cost of zero.
    /// </summary>
    public sealed class SqliteAnimalAcquisitionCostStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAnimalAcquisitionCostStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<decimal> GetRecordedAcquisitionCostAsync(AnimalId animalId,
            string farmId, long saleHour, string currencyCode,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (saleHour < 0) throw new ArgumentOutOfRangeException(nameof(saleHour));
            if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
                throw new ArgumentException("A three-letter currency code is required.", nameof(currencyCode));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"
                WITH latest_transfer AS (
                    SELECT transfer_id, reference_code, new_owner_farm_id
                    FROM animal_ownership_transfers
                    WHERE animal_id = $animal AND simulation_hour <= $saleHour
                    ORDER BY simulation_hour DESC, transfer_id DESC
                    LIMIT 1
                )
                SELECT t.reference_code, f.amount_decimal, f.currency_code, f.transaction_type
                FROM latest_transfer t
                LEFT JOIN farm_finance_transactions f
                  ON f.farm_id = t.new_owner_farm_id
                 AND f.reference_code = t.reference_code
                WHERE t.new_owner_farm_id = $farm";
            command.Parameters.AddWithValue("$animal", animalId.ToString());
            command.Parameters.AddWithValue("$saleHour", saleHour);
            command.Parameters.AddWithValue("$farm", farmId.Trim());

            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                // No incoming transfer is valid for animals born on this farm or
                // animals whose initial ownership predates transfer-history tracking.
                return 0m;
            }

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