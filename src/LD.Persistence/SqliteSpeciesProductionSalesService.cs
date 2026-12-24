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
    /// Reads realized production sales for one farm. It deliberately reads sale settlements,
    /// not production records or asking prices, and preserves unresolved legacy species as null.
    /// </summary>
    public sealed class SqliteSpeciesProductionSalesService
    {
        private readonly SqliteDatabase _database;

        public SqliteSpeciesProductionSalesService(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<IReadOnlyList<SpeciesProductionSalesSummary>> ReadAsync(
            string farmId, long windowStartHour, long windowEndHour,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (windowStartHour < 0 || windowEndHour < windowStartHour)
                throw new ArgumentOutOfRangeException(nameof(windowEndHour),
                    "Sales window must be a valid non-negative interval.");

            var groups = new Dictionary<string, Accumulator>(StringComparer.Ordinal);
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT l.species_code, l.output_type, l.unit_code,
                    s.currency_code, s.simulation_hour, s.quantity_sold, s.total_price_decimal
                FROM farm_production_lot_sales s
                INNER JOIN farm_production_lots l
                    ON l.farm_id = s.farm_id AND l.lot_id = s.lot_id
                WHERE s.farm_id = $farm
                    AND s.simulation_hour >= $start AND s.simulation_hour <= $end
                ORDER BY s.simulation_hour, s.sale_id";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$start", windowStartHour);
            command.Parameters.AddWithValue("$end", windowEndHour);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                string species = reader.IsDBNull(0) ? null : reader.GetString(0);
                var outputType = (ProductionOutputType)reader.GetInt32(1);
                if (!Enum.IsDefined(typeof(ProductionOutputType), outputType))
                    throw new InvalidOperationException("Database contains an unknown production output type.");
                string unit = reader.GetString(2);
                string currency = reader.GetString(3);
                long hour = reader.GetInt64(4);
                decimal quantity = (decimal)reader.GetDouble(5);
                decimal revenue = decimal.Parse(reader.GetString(6), CultureInfo.InvariantCulture);
                string key = (species ?? "\0") + "\u001f" + (int)outputType + "\u001f" + unit + "\u001f" + currency;
                if (!groups.TryGetValue(key, out var group))
                {
                    group = new Accumulator(species, outputType, unit, currency, hour);
                    groups.Add(key, group);
                }
                group.Add(quantity, revenue, hour);
            }

            var summaries = new List<SpeciesProductionSalesSummary>(groups.Count);
            foreach (var group in groups.Values)
                summaries.Add(group.ToSummary());
            summaries.Sort((a, b) =>
            {
                int speciesOrder = string.Compare(a.SpeciesCode, b.SpeciesCode, StringComparison.Ordinal);
                if (speciesOrder != 0) return speciesOrder;
                int outputOrder = a.OutputType.CompareTo(b.OutputType);
                if (outputOrder != 0) return outputOrder;
                int unitOrder = string.Compare(a.UnitCode, b.UnitCode, StringComparison.Ordinal);
                return unitOrder != 0 ? unitOrder : string.Compare(a.CurrencyCode, b.CurrencyCode, StringComparison.Ordinal);
            });
            return summaries.AsReadOnly();
        }

        private sealed class Accumulator
        {
            private readonly string _species;
            private readonly ProductionOutputType _outputType;
            private readonly string _unit;
            private readonly string _currency;
            private decimal _quantity;
            private decimal _revenue;
            private long _count;
            private long _firstHour;
            private long _lastHour;

            public Accumulator(string species, ProductionOutputType outputType,
                string unit, string currency, long firstHour)
            {
                _species = species;
                _outputType = outputType;
                _unit = unit;
                _currency = currency;
                _firstHour = firstHour;
                _lastHour = firstHour;
            }

            public void Add(decimal quantity, decimal revenue, long hour)
            {
                _quantity = checked(_quantity + quantity);
                _revenue = checked(_revenue + revenue);
                _count = checked(_count + 1);
                if (hour < _firstHour) _firstHour = hour;
                if (hour > _lastHour) _lastHour = hour;
            }

            public SpeciesProductionSalesSummary ToSummary() =>
                new SpeciesProductionSalesSummary(_species, _outputType, _unit, _currency,
                    _quantity, _revenue, _count, _firstHour, _lastHour);
        }
    }
}