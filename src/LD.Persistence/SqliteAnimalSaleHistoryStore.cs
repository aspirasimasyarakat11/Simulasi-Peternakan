using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>Reads completed seller-side animal sales from their exact transfer and ledger references.</summary>
    public sealed class SqliteAnimalSaleHistoryStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAnimalSaleHistoryStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>Reads completed animal trades where the farm was either seller or buyer.</summary>
        public Task<IReadOnlyList<PersistedAnimalSaleSettlement>> ReadSalesInvolvingFarmAsync(
            string farmId, long startHour, long endHour,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (startHour < 0 || endHour < startHour)
                throw new ArgumentOutOfRangeException(nameof(endHour));
            return ReadSalesAsync(farmId.Trim(), startHour, endHour, true, cancellationToken);
        }

        private async Task<IReadOnlyList<PersistedAnimalSaleSettlement>> ReadSalesAsync(
            string farmId, long startHour, long endHour, bool includeBuyerSales,
            CancellationToken cancellationToken)
        {
            var results = new List<PersistedAnimalSaleSettlement>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"
                SELECT t.transfer_id, t.animal_id, t.previous_owner_farm_id,
                       t.new_owner_farm_id, t.simulation_hour, t.reference_code,
                       seller.transaction_id, seller.amount_decimal, seller.currency_code,
                       seller.balance_after_decimal, seller.transaction_type,
                       buyer.transaction_id, buyer.amount_decimal, buyer.currency_code,
                       buyer.balance_after_decimal, buyer.transaction_type
                FROM animal_ownership_transfers t
                INNER JOIN farm_finance_transactions seller
                  ON seller.farm_id = t.previous_owner_farm_id
                 AND seller.reference_code = t.reference_code
                INNER JOIN farm_finance_transactions buyer
                  ON buyer.farm_id = t.new_owner_farm_id
                 AND buyer.reference_code = t.reference_code
                WHERE (t.previous_owner_farm_id = $farm OR ($includeBuyer = 1 AND t.new_owner_farm_id = $farm))
                  AND t.simulation_hour >= $start AND t.simulation_hour <= $end
                ORDER BY t.simulation_hour, t.recorded_at_utc, t.transfer_id";
            command.Parameters.AddWithValue("$farm", farmId);
            command.Parameters.AddWithValue("$includeBuyer", includeBuyerSales ? 1 : 0);
            command.Parameters.AddWithValue("$start", startHour);
            command.Parameters.AddWithValue("$end", endHour);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                if (reader.GetInt32(10) != (int)FinanceTransactionType.AnimalSale ||
                    reader.GetInt32(15) != (int)FinanceTransactionType.AnimalPurchase)
                    throw new InvalidOperationException("Animal transfer reference does not resolve to matching sale and purchase ledger entries.");
                string currency = reader.GetString(8);
                if (!string.Equals(currency, reader.GetString(13), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Buyer and seller animal trade currencies do not match.");
                results.Add(new PersistedAnimalSaleSettlement(
                    Guid.Parse(reader.GetString(0)), Guid.Parse(reader.GetString(11)),
                    Guid.Parse(reader.GetString(6)), new AnimalId(Guid.Parse(reader.GetString(1))),
                    reader.GetString(2), reader.GetString(3), new SimulationTime(reader.GetInt64(4)),
                    decimal.Parse(reader.GetString(7), CultureInfo.InvariantCulture), currency,
                    decimal.Parse(reader.GetString(14), CultureInfo.InvariantCulture),
                    decimal.Parse(reader.GetString(9), CultureInfo.InvariantCulture), reader.GetString(5)));
            }
            return results;
        }

        public async Task<IReadOnlyList<PersistedAnimalSaleSettlement>> ReadSellerSalesAsync(
            string farmId, long startHour, long endHour,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (startHour < 0 || endHour < startHour)
                throw new ArgumentOutOfRangeException(nameof(endHour));
            return ReadSalesAsync(farmId.Trim(), startHour, endHour, false, cancellationToken);
        }
    }
}
