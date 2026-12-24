using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Reports only direct animal expenses whose immutable event is linked to its
    /// matching settled finance debit. Shared payroll and farm overhead are excluded.
    /// </summary>
    public sealed class SqliteSpeciesDirectExpenseStore
    {
        private readonly SqliteDatabase _database;

        public SqliteSpeciesDirectExpenseStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<IReadOnlyList<SpeciesDirectExpenseSummary>> GetFarmSummaryAsync(
            string farmId, long windowStartHour, long windowEndHour,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (windowStartHour < 0 || windowEndHour < windowStartHour)
                throw new ArgumentOutOfRangeException(nameof(windowEndHour));

            const string sql = @"
                SELECT a.species_code, 'feed' AS cost_category, e.currency_code,
                       CAST(e.total_cost_decimal AS TEXT), e.simulation_hour
                FROM animal_feed_consumption_events e
                INNER JOIN animals a ON a.animal_id = e.animal_id
                INNER JOIN farm_finance_transactions f
                    ON f.farm_id = e.farm_id
                   AND f.reference_code = e.reference_code
                   AND f.transaction_type = 3
                   AND f.simulation_hour = e.simulation_hour
                   AND f.amount_decimal = e.total_cost_decimal
                   AND f.currency_code = e.currency_code
                WHERE e.farm_id = $farm
                  AND e.simulation_hour >= $start AND e.simulation_hour <= $end
                  AND CAST(e.total_cost_decimal AS REAL) > 0
                UNION ALL
                SELECT a.species_code, 'veterinary' AS cost_category, e.currency_code,
                       CAST(e.cost AS TEXT), e.simulation_hour
                FROM animal_treatment_events e
                INNER JOIN animals a ON a.animal_id = e.animal_id
                INNER JOIN farm_finance_transactions f
                    ON f.farm_id = e.farm_id
                   AND f.reference_code = e.finance_reference_code
                   AND f.transaction_type = 8
                   AND f.simulation_hour = e.simulation_hour
                   AND f.amount_decimal = e.cost
                   AND f.currency_code = e.currency_code
                WHERE e.farm_id = $farm
                  AND e.simulation_hour >= $start AND e.simulation_hour <= $end
                  AND e.finance_reference_code IS NOT NULL
                  AND CAST(e.cost AS REAL) > 0
                ORDER BY 1, 2, 3, 5";

            var groups = new List<Accumulator>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$start", windowStartHour);
            command.Parameters.AddWithValue("$end", windowEndHour);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                string species = reader.GetString(0);
                string category = reader.GetString(1);
                string currency = reader.GetString(2);
                decimal cost = decimal.Parse(reader.GetString(3), CultureInfo.InvariantCulture);
                long hour = reader.GetInt64(4);
                Accumulator group = null;
                foreach (var candidate in groups)
                    if (candidate.Matches(species, category, currency)) { group = candidate; break; }
                if (group == null)
                {
                    group = new Accumulator(species, category, currency, hour);
                    groups.Add(group);
                }
                group.Add(cost, hour);
            }

            var result = new List<SpeciesDirectExpenseSummary>(groups.Count);
            foreach (var group in groups) result.Add(group.ToSummary());
            return result.AsReadOnly();
        }

        private sealed class Accumulator
        {
            private decimal _cost;
            private long _count;
            private long _first;
            private long _last;
            public string Species { get; }
            public string Category { get; }
            public string Currency { get; }

            public Accumulator(string species, string category, string currency, long hour)
            {
                Species = species; Category = category; Currency = currency;
                _first = hour; _last = hour;
            }
            public bool Matches(string species, string category, string currency) =>
                string.Equals(Species, species, StringComparison.Ordinal) &&
                string.Equals(Category, category, StringComparison.Ordinal) &&
                string.Equals(Currency, currency, StringComparison.Ordinal);
            public void Add(decimal cost, long hour)
            {
                _cost = checked(_cost + cost); _count++;
                if (hour < _first) _first = hour;
                if (hour > _last) _last = hour;
            }
            public SpeciesDirectExpenseSummary ToSummary() =>
                new SpeciesDirectExpenseSummary(Species, Category, Currency, _cost, _count, _first, _last);
        }
    }
}