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


        /// <summary>Finds when the seller most recently acquired this animal before the exact sale.</summary>
        public async Task<long> GetOwnershipStartHourAsync(
            PersistedAnimalSaleSettlement settlement,
            CancellationToken cancellationToken = default)
        {
            if (settlement == null) throw new ArgumentNullException(nameof(settlement));
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"
                WITH sale_transfer AS (
                    SELECT previous_owner_farm_id, simulation_hour, recorded_at_utc
                    FROM animal_ownership_transfers
                    WHERE transfer_id = $saleTransfer AND animal_id = $animal
                )
                SELECT s.previous_owner_farm_id, incoming.simulation_hour
                FROM sale_transfer s
                LEFT JOIN animal_ownership_transfers incoming
                  ON incoming.animal_id = $animal
                 AND incoming.new_owner_farm_id = $farm
                 AND (incoming.simulation_hour < s.simulation_hour OR
                      (incoming.simulation_hour = s.simulation_hour AND incoming.recorded_at_utc < s.recorded_at_utc))
                ORDER BY incoming.simulation_hour DESC, incoming.recorded_at_utc DESC, incoming.transfer_id DESC
                LIMIT 1";
            command.Parameters.AddWithValue("$saleTransfer", settlement.TransferId.ToString("D"));
            command.Parameters.AddWithValue("$animal", settlement.AnimalId.ToString());
            command.Parameters.AddWithValue("$farm", settlement.SellerFarmId.Trim());

            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException("The sale settlement has no matching ownership transfer.");
            if (!string.Equals(reader.GetString(0), settlement.SellerFarmId.Trim(), StringComparison.Ordinal))
                throw new InvalidOperationException("Sale transfer does not identify the settlement seller as the previous owner.");
            // No incoming transfer means the animal was born on, or initially registered to, this farm.
            return reader.IsDBNull(1) ? 0L : reader.GetInt64(1);
        }

        public async Task<decimal> GetRecordedAcquisitionCostAsync(
            PersistedAnimalSaleSettlement settlement, long ownershipStartHour,
            CancellationToken cancellationToken = default)
        {
            if (settlement == null) throw new ArgumentNullException(nameof(settlement));
            if (ownershipStartHour < 0 || ownershipStartHour > settlement.SettledAt.TotalHours)
                throw new ArgumentOutOfRangeException(nameof(ownershipStartHour));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"
                WITH sale_transfer AS (
                    SELECT previous_owner_farm_id, simulation_hour, recorded_at_utc
                    FROM animal_ownership_transfers
                    WHERE transfer_id = $saleTransfer AND animal_id = $animal
                ),
                latest_incoming AS (
                    SELECT t.reference_code, t.new_owner_farm_id
                    FROM animal_ownership_transfers t
                    CROSS JOIN sale_transfer s
                    WHERE t.animal_id = $animal
                      AND t.new_owner_farm_id = $farm
                      AND t.simulation_hour <= $ownershipStartHour
                      AND (t.simulation_hour < s.simulation_hour OR
                           (t.simulation_hour = s.simulation_hour AND t.recorded_at_utc < s.recorded_at_utc))
                    ORDER BY t.simulation_hour DESC, t.recorded_at_utc DESC, t.transfer_id DESC
                    LIMIT 1
                )
                SELECT s.previous_owner_farm_id, i.new_owner_farm_id,
                       f.amount_decimal, f.currency_code, f.transaction_type
                FROM sale_transfer s
                LEFT JOIN latest_incoming i ON 1 = 1
                LEFT JOIN farm_finance_transactions f
                  ON f.farm_id = i.new_owner_farm_id AND f.reference_code = i.reference_code";
            command.Parameters.AddWithValue("$saleTransfer", settlement.TransferId.ToString("D"));
            command.Parameters.AddWithValue("$animal", settlement.AnimalId.ToString());
            command.Parameters.AddWithValue("$farm", settlement.SellerFarmId.Trim());
            command.Parameters.AddWithValue("$ownershipStartHour", ownershipStartHour);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException("The sale settlement has no matching ownership transfer.");
            if (!string.Equals(reader.GetString(0), settlement.SellerFarmId.Trim(), StringComparison.Ordinal))
                throw new InvalidOperationException("Sale transfer does not identify the settlement seller as the previous owner.");
            if (reader.IsDBNull(1)) return 0m;
            if (!string.Equals(reader.GetString(1), settlement.SellerFarmId.Trim(), StringComparison.Ordinal))
                throw new InvalidOperationException("The acquisition transfer does not identify the reporting seller as owner.");
            if (reader.IsDBNull(2) || reader.IsDBNull(3) || reader.IsDBNull(4))
                throw new InvalidOperationException("The incoming ownership transfer has no matching purchase ledger entry.");
            if (reader.GetInt32(4) != (int)FinanceTransactionType.AnimalPurchase)
                throw new InvalidOperationException("The incoming transfer reference is not an animal purchase.");
            if (!string.Equals(reader.GetString(3), settlement.CurrencyCode.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Acquisition cost currency differs from sale settlement currency.");
            decimal amount = decimal.Parse(reader.GetString(2), CultureInfo.InvariantCulture);
            if (amount <= 0m) throw new InvalidOperationException("Recorded acquisition cost must be positive.");
            return amount;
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