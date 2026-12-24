using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Maintains lot-level produced/available balances and atomically settles production
    /// sales into the farm cash ledger. Lots are created from traceable animal output records.
    /// </summary>
    public sealed class SqliteProductionInventoryStore
    {
        private readonly SqliteDatabase _database;

        public SqliteProductionInventoryStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<ProductionLotInventory> GetLotAsync(string farmId, string lotId,
            CancellationToken cancellationToken = default)
        {
            ValidateIds(farmId, lotId);
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT species_code, output_type, unit_code, quantity_produced, quantity_available,
                quality_weighted_total, first_recorded_hour, last_recorded_hour
                FROM farm_production_lots WHERE farm_id = $farm AND lot_id = $lot";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$lot", lotId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) return null;
            string speciesCode = reader.IsDBNull(0) ? null : reader.GetString(0);
            var outputType = (ProductionOutputType)reader.GetInt32(1);
            if (!Enum.IsDefined(typeof(ProductionOutputType), outputType))
                throw new InvalidOperationException("Database contains an unknown production output type.");
            return new ProductionLotInventory(farmId.Trim(), lotId.Trim(), outputType,
                reader.GetString(2), reader.GetDouble(3), reader.GetDouble(4),
                reader.GetDouble(5), reader.GetInt64(6), reader.GetInt64(7), speciesCode);
        }

        public async Task<IReadOnlyList<ProductionLotInventory>> GetLotsByFarmAsync(string farmId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var lots = new List<ProductionLotInventory>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT lot_id, species_code, output_type, unit_code, quantity_produced,
                quantity_available, quality_weighted_total, first_recorded_hour, last_recorded_hour
                FROM farm_production_lots WHERE farm_id = $farm ORDER BY output_type, lot_id";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                string speciesCode = reader.IsDBNull(1) ? null : reader.GetString(1);
                var outputType = (ProductionOutputType)reader.GetInt32(2);
                if (!Enum.IsDefined(typeof(ProductionOutputType), outputType))
                    throw new InvalidOperationException("Database contains an unknown production output type.");
                lots.Add(new ProductionLotInventory(farmId.Trim(), reader.GetString(0), outputType,
                    reader.GetString(3), reader.GetDouble(4), reader.GetDouble(5),
                    reader.GetDouble(6), reader.GetInt64(7), reader.GetInt64(8), speciesCode));
            }
            return lots.AsReadOnly();
        }

        public async Task<PersistedProductionLotSale> SellLotAsync(string farmId, string lotId,
            decimal quantity, decimal unitPrice, string currencyCode, SimulationTime soldAt,
            string referenceCode, CancellationToken cancellationToken = default)
        {
            ValidateIds(farmId, lotId);
            if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
            if (unitPrice <= 0) throw new ArgumentOutOfRangeException(nameof(unitPrice));
            if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
                throw new ArgumentException("A three-letter currency code is required.", nameof(currencyCode));
            if (string.IsNullOrWhiteSpace(referenceCode))
                throw new ArgumentException("Sale reference code is required.", nameof(referenceCode));

            string farm = farmId.Trim();
            string lot = lotId.Trim();
            string currency = currencyCode.Trim().ToUpperInvariant();
            string reference = referenceCode.Trim();
            double quantityAsDouble = (double)quantity;
            if (double.IsNaN(quantityAsDouble) || double.IsInfinity(quantityAsDouble) || quantityAsDouble <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantity));
            decimal totalPrice = checked(quantity * unitPrice);

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            double available;
            await using (var stock = connection.CreateCommand())
            {
                stock.Transaction = (SqliteTransaction)transaction;
                stock.CommandText = @"SELECT quantity_available FROM farm_production_lots
                    WHERE farm_id = $farm AND lot_id = $lot";
                stock.Parameters.AddWithValue("$farm", farm);
                stock.Parameters.AddWithValue("$lot", lot);
                var result = await stock.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                if (result == null || result == DBNull.Value)
                    throw new InvalidOperationException("Production lot was not found.");
                available = Convert.ToDouble(result, CultureInfo.InvariantCulture);
            }
            if (quantityAsDouble > available)
                throw new InvalidOperationException("Insufficient production lot inventory.");

            long latestSequence;
            long latestHour;
            decimal currentBalance;
            string ledgerCurrency;
            await using (var ledger = connection.CreateCommand())
            {
                ledger.Transaction = (SqliteTransaction)transaction;
                ledger.CommandText = @"SELECT entry_sequence, simulation_hour, balance_after_decimal, currency_code
                    FROM farm_finance_transactions WHERE farm_id = $farm
                    ORDER BY entry_sequence DESC LIMIT 1";
                ledger.Parameters.AddWithValue("$farm", farm);
                await using var reader = await ledger.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    throw new InvalidOperationException("Farm finance ledger is not initialized.");
                latestSequence = reader.GetInt64(0);
                latestHour = reader.GetInt64(1);
                currentBalance = decimal.Parse(reader.GetString(2), CultureInfo.InvariantCulture);
                ledgerCurrency = reader.GetString(3);
            }
            if (!string.Equals(ledgerCurrency, currency, StringComparison.Ordinal))
                throw new InvalidOperationException("Sale currency must match the farm finance ledger.");
            if (soldAt.TotalHours < latestHour)
                throw new InvalidOperationException("Production sale must be chronological.");
            decimal balanceAfter = checked(currentBalance + totalPrice);

            Guid financeId = Guid.NewGuid();
            Guid saleId = Guid.NewGuid();
            await using (var finance = connection.CreateCommand())
            {
                finance.Transaction = (SqliteTransaction)transaction;
                finance.CommandText = @"INSERT INTO farm_finance_transactions
                    (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
                     amount_decimal, currency_code, description, reference_code, balance_after_decimal)
                    VALUES ($farm, $sequence, $id, $hour, $type, $amount, $currency,
                            $description, $reference, $balance)";
                finance.Parameters.AddWithValue("$farm", farm);
                finance.Parameters.AddWithValue("$sequence", latestSequence + 1);
                finance.Parameters.AddWithValue("$id", financeId.ToString("D"));
                finance.Parameters.AddWithValue("$hour", soldAt.TotalHours);
                finance.Parameters.AddWithValue("$type", (int)FinanceTransactionType.ProductionSale);
                finance.Parameters.AddWithValue("$amount", totalPrice.ToString(CultureInfo.InvariantCulture));
                finance.Parameters.AddWithValue("$currency", currency);
                finance.Parameters.AddWithValue("$description", "Production lot sale: " + lot);
                finance.Parameters.AddWithValue("$reference", reference);
                finance.Parameters.AddWithValue("$balance", balanceAfter.ToString(CultureInfo.InvariantCulture));
                await finance.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await using (var sale = connection.CreateCommand())
            {
                sale.Transaction = (SqliteTransaction)transaction;
                sale.CommandText = @"INSERT INTO farm_production_lot_sales
                    (sale_id, farm_id, lot_id, simulation_hour, quantity_sold,
                     unit_price_decimal, total_price_decimal, currency_code, reference_code,
                     finance_transaction_id, recorded_at_utc)
                    VALUES ($id, $farm, $lot, $hour, $quantity, $unitPrice, $total,
                            $currency, $reference, $finance, $created)";
                sale.Parameters.AddWithValue("$id", saleId.ToString("D"));
                sale.Parameters.AddWithValue("$farm", farm);
                sale.Parameters.AddWithValue("$lot", lot);
                sale.Parameters.AddWithValue("$hour", soldAt.TotalHours);
                sale.Parameters.AddWithValue("$quantity", quantityAsDouble);
                sale.Parameters.AddWithValue("$unitPrice", unitPrice.ToString(CultureInfo.InvariantCulture));
                sale.Parameters.AddWithValue("$total", totalPrice.ToString(CultureInfo.InvariantCulture));
                sale.Parameters.AddWithValue("$currency", currency);
                sale.Parameters.AddWithValue("$reference", reference);
                sale.Parameters.AddWithValue("$finance", financeId.ToString("D"));
                sale.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
                await sale.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return new PersistedProductionLotSale(saleId, farm, lot, soldAt, quantity,
                unitPrice, totalPrice, currency, reference, financeId);
        }

        public async Task<IReadOnlyList<PersistedProductionLotSale>> ReadSalesByLotAsync(
            string farmId, string lotId, CancellationToken cancellationToken = default)
        {
            ValidateIds(farmId, lotId);
            var sales = new List<PersistedProductionLotSale>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT sale_id, simulation_hour, quantity_sold,
                unit_price_decimal, total_price_decimal, currency_code, reference_code,
                finance_transaction_id FROM farm_production_lot_sales
                WHERE farm_id = $farm AND lot_id = $lot
                ORDER BY simulation_hour, sale_id";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$lot", lotId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                sales.Add(new PersistedProductionLotSale(Guid.Parse(reader.GetString(0)),
                    farmId.Trim(), lotId.Trim(), new SimulationTime(reader.GetInt64(1)),
                    (decimal)reader.GetDouble(2),
                    decimal.Parse(reader.GetString(3), CultureInfo.InvariantCulture),
                    decimal.Parse(reader.GetString(4), CultureInfo.InvariantCulture),
                    reader.GetString(5), reader.GetString(6), Guid.Parse(reader.GetString(7))));
            return sales.AsReadOnly();
        }

        private static void ValidateIds(string farmId, string lotId)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (string.IsNullOrWhiteSpace(lotId))
                throw new ArgumentException("Production lot ID is required.", nameof(lotId));
        }
    }
}
