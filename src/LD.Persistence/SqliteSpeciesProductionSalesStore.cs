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
    /// Reads realized production sales from the immutable lot-sale ledger.
    /// Production observations and unsold inventory are deliberately excluded.
    /// </summary>
    public sealed class SqliteSpeciesProductionSalesStore
    {
        private readonly SqliteDatabase _database;

        public SqliteSpeciesProductionSalesStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<IReadOnlyList<SpeciesProductionSalesSummary>> GetFarmSummaryAsync(
            string farmId, long windowStartHour, long windowEndHour,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (windowStartHour < 0 || windowEndHour < windowStartHour)
                throw new ArgumentOutOfRangeException(nameof(windowEndHour),
                    "Sales reporting window must be a valid non-negative interval.");

            var summaries = new List<SpeciesProductionSalesSummary>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"
                SELECT l.species_code, l.output_type, l.unit_code, s.currency_code,
                       SUM(s.quantity_sold), COUNT(*), COUNT(DISTINCT s.lot_id),
                       MIN(s.simulation_hour), MAX(s.simulation_hour)
                FROM farm_production_lot_sales s
                INNER JOIN farm_production_lots l
                    ON l.farm_id = s.farm_id AND l.lot_id = s.lot_id
                WHERE s.farm_id = $farm
                  AND s.simulation_hour >= $start AND s.simulation_hour <= $end
                GROUP BY l.species_code, l.output_type, l.unit_code, s.currency_code
                ORDER BY l.species_code, l.output_type, l.unit_code, s.currency_code";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$start", windowStartHour);
            command.Parameters.AddWithValue("$end", windowEndHour);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                string speciesCode = reader.IsDBNull(0) ? null : reader.GetString(0);
                var outputType = (ProductionOutputType)reader.GetInt32(1);
                if (!Enum.IsDefined(typeof(ProductionOutputType), outputType))
                    throw new InvalidOperationException("Database contains an unknown production output type.");

                // Decimal prices are stored as invariant text to avoid binary floating-point
                // rounding. Sum the persisted sale values in decimal rather than SQL REAL.
                decimal revenue = 0m;
                await using (var revenueCommand = connection.CreateCommand())
                {
                    revenueCommand.CommandText = @"
                        SELECT s.total_price_decimal
                        FROM farm_production_lot_sales s
                        INNER JOIN farm_production_lots l
                            ON l.farm_id = s.farm_id AND l.lot_id = s.lot_id
                        WHERE s.farm_id = $farm
                          AND s.simulation_hour >= $start AND s.simulation_hour <= $end
                          AND l.species_code IS $species
                          AND l.output_type = $type AND l.unit_code = $unit
                          AND s.currency_code = $currency";
                    revenueCommand.Parameters.AddWithValue("$farm", farmId.Trim());
                    revenueCommand.Parameters.AddWithValue("$start", windowStartHour);
                    revenueCommand.Parameters.AddWithValue("$end", windowEndHour);
                    revenueCommand.Parameters.AddWithValue("$species", (object)speciesCode ?? DBNull.Value);
                    revenueCommand.Parameters.AddWithValue("$type", (int)outputType);
                    revenueCommand.Parameters.AddWithValue("$unit", reader.GetString(2));
                    revenueCommand.Parameters.AddWithValue("$currency", reader.GetString(3));
                    await using var revenueReader = await revenueCommand.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                    while (await revenueReader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        revenue = checked(revenue + decimal.Parse(revenueReader.GetString(0), CultureInfo.InvariantCulture));
                }

                summaries.Add(new SpeciesProductionSalesSummary(speciesCode, outputType,
                    reader.GetString(2), reader.GetString(3), reader.GetDouble(4), revenue,
                    reader.GetInt64(5), reader.GetInt64(6), reader.GetInt64(7), reader.GetInt64(8)));
            }
            return summaries.AsReadOnly();
        }
    }
}