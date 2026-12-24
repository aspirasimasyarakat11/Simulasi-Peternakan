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

            var groups = new List<SalesAccumulator>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"
                SELECT l.species_code, l.output_type, l.unit_code, s.currency_code,
                       s.quantity_sold, s.total_price_decimal, s.simulation_hour, s.lot_id
                FROM farm_production_lot_sales s
                INNER JOIN farm_production_lots l
                    ON l.farm_id = s.farm_id AND l.lot_id = s.lot_id
                WHERE s.farm_id = $farm
                  AND s.simulation_hour >= $start AND s.simulation_hour <= $end
                ORDER BY l.species_code, l.output_type, l.unit_code, s.currency_code,
                         s.simulation_hour, s.sale_id";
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

                string unitCode = reader.GetString(2);
                string currencyCode = reader.GetString(3);
                double quantity = reader.GetDouble(4);
                decimal revenue = decimal.Parse(reader.GetString(5), CultureInfo.InvariantCulture);
                long hour = reader.GetInt64(6);
                string lotId = reader.GetString(7);

                SalesAccumulator group = null;
                for (int i = 0; i < groups.Count; i++)
                {
                    if (groups[i].Matches(speciesCode, outputType, unitCode, currencyCode))
                    {
                        group = groups[i];
                        break;
                    }
                }
                if (group == null)
                {
                    group = new SalesAccumulator(speciesCode, outputType, unitCode, currencyCode, hour);
                    groups.Add(group);
                }
                group.Add(quantity, revenue, hour, lotId);
            }

            var summaries = new List<SpeciesProductionSalesSummary>(groups.Count);
            foreach (var group in groups)
                summaries.Add(group.ToSummary());
            return summaries.AsReadOnly();
        }

        private sealed class SalesAccumulator
        {
            private readonly HashSet<string> _lotIds = new HashSet<string>(StringComparer.Ordinal);
            private double _quantity;
            private decimal _revenue;
            private long _saleCount;
            private long _firstHour;
            private long _lastHour;

            public string SpeciesCode { get; }
            public ProductionOutputType OutputType { get; }
            public string UnitCode { get; }
            public string CurrencyCode { get; }

            public SalesAccumulator(string speciesCode, ProductionOutputType outputType,
                string unitCode, string currencyCode, long firstHour)
            {
                SpeciesCode = speciesCode;
                OutputType = outputType;
                UnitCode = unitCode;
                CurrencyCode = currencyCode;
                _firstHour = firstHour;
                _lastHour = firstHour;
            }

            public bool Matches(string speciesCode, ProductionOutputType outputType,
                string unitCode, string currencyCode) =>
                string.Equals(SpeciesCode, speciesCode, StringComparison.Ordinal) &&
                OutputType == outputType &&
                string.Equals(UnitCode, unitCode, StringComparison.Ordinal) &&
                string.Equals(CurrencyCode, currencyCode, StringComparison.Ordinal);

            public void Add(double quantity, decimal revenue, long hour, string lotId)
            {
                _quantity += quantity;
                if (double.IsNaN(_quantity) || double.IsInfinity(_quantity))
                    throw new InvalidOperationException("Production sale quantity exceeds the supported range.");
                _revenue = checked(_revenue + revenue);
                _saleCount++;
                _lotIds.Add(lotId);
                if (hour < _firstHour) _firstHour = hour;
                if (hour > _lastHour) _lastHour = hour;
            }

            public SpeciesProductionSalesSummary ToSummary() =>
                new SpeciesProductionSalesSummary(SpeciesCode, OutputType, UnitCode, CurrencyCode,
                    _quantity, _revenue, _saleCount, _lotIds.Count, _firstHour, _lastHour);
        }
    }
}