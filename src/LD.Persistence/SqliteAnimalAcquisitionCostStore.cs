using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Resolves an animal's purchase price from the exact ownership-transfer reference
    /// and the matching buyer-side AnimalPurchase ledger entry.
    /// </summary>
    public sealed class SqliteAnimalAcquisitionCostStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAnimalAcquisitionCostStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<decimal> ReadRequiredAsync(AnimalId animalId, string farmId,
            long ownershipStartHour, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (ownershipStartHour < 0)
                throw new ArgumentOutOfRangeException(nameof(ownershipStartHour));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT f.amount_decimal
                FROM animal_ownership_transfers t
                INNER JOIN farm_finance_transactions f
                    ON f.farm_id = t.new_owner_farm_id
                   AND f.reference_code = t.reference_code
                   AND f.transaction_type = $purchaseType
                   AND f.simulation_hour = t.simulation_hour
                WHERE t.animal_id = $animal
                  AND t.new_owner_farm_id = $farm
                  AND t.simulation_hour = $startHour";
            command.Parameters.AddWithValue("$purchaseType", (int)FinanceTransactionType.AnimalPurchase);
            command.Parameters.AddWithValue("$animal", animalId.ToString());
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$startHour", ownershipStartHour);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException(
                    "No linked animal purchase transaction exists for this ownership period. " +
                    "Provide an explicitly recorded acquisition cost for starting or legacy stock.");
            decimal amount = decimal.Parse(reader.GetString(0), CultureInfo.InvariantCulture);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException("More than one acquisition transaction matched this animal ownership period.");
            return amount;
        }
    }
}