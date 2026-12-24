using System;
using System.Collections.Generic;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Combines realized production-lot sales and settled direct expenses.
    /// It never treats unsold production as revenue or allocates shared overhead.
    /// </summary>
    public static class SpeciesOperatingResultProjector
    {
        public static IReadOnlyList<SpeciesOperatingResult> Project(
            IReadOnlyList<SpeciesProductionSalesSummary> sales,
            IReadOnlyList<SpeciesDirectExpenseSummary> expenses)
        {
            if (sales == null) throw new ArgumentNullException(nameof(sales));
            if (expenses == null) throw new ArgumentNullException(nameof(expenses));

            var groups = new List<Accumulator>();
            foreach (var sale in sales)
            {
                if (sale == null) throw new ArgumentException("Sales summaries cannot contain null entries.", nameof(sales));
                if (string.IsNullOrWhiteSpace(sale.SpeciesCode) || string.IsNullOrWhiteSpace(sale.CurrencyCode))
                    continue;
                var group = FindOrCreate(groups, sale.SpeciesCode, sale.CurrencyCode);
                group.AddRevenue(sale.RealizedRevenue, sale.SaleCount);
            }

            foreach (var expense in expenses)
            {
                if (expense == null) throw new ArgumentException("Expense summaries cannot contain null entries.", nameof(expenses));
                if (string.IsNullOrWhiteSpace(expense.SpeciesCode) || string.IsNullOrWhiteSpace(expense.CurrencyCode))
                    continue;
                var group = FindOrCreate(groups, expense.SpeciesCode, expense.CurrencyCode);
                group.AddExpense(expense.CostCategory, expense.ActualCost, expense.EventCount);
            }

            groups.Sort((left, right) =>
            {
                int species = StringComparer.Ordinal.Compare(left.SpeciesCode, right.SpeciesCode);
                return species != 0 ? species : StringComparer.Ordinal.Compare(left.CurrencyCode, right.CurrencyCode);
            });

            var results = new List<SpeciesOperatingResult>(groups.Count);
            foreach (var group in groups) results.Add(group.ToResult());
            return results.AsReadOnly();
        }

        private static Accumulator FindOrCreate(List<Accumulator> groups, string species, string currency)
        {
            foreach (var group in groups)
                if (string.Equals(group.SpeciesCode, species, StringComparison.Ordinal) &&
                    string.Equals(group.CurrencyCode, currency, StringComparison.Ordinal))
                    return group;
            var created = new Accumulator(species, currency);
            groups.Add(created);
            return created;
        }

        private sealed class Accumulator
        {
            private decimal _revenue;
            private decimal _feed;
            private decimal _veterinary;
            private decimal _other;
            private long _saleCount;
            private long _expenseCount;

            public string SpeciesCode { get; }
            public string CurrencyCode { get; }

            public Accumulator(string speciesCode, string currencyCode)
            {
                SpeciesCode = speciesCode;
                CurrencyCode = currencyCode;
            }

            public void AddRevenue(decimal amount, long count)
            {
                _revenue = checked(_revenue + amount);
                _saleCount = checked(_saleCount + count);
            }

            public void AddExpense(string category, decimal amount, long count)
            {
                if (string.Equals(category, "feed", StringComparison.OrdinalIgnoreCase))
                    _feed = checked(_feed + amount);
                else if (string.Equals(category, "veterinary", StringComparison.OrdinalIgnoreCase))
                    _veterinary = checked(_veterinary + amount);
                else
                    _other = checked(_other + amount);
                _expenseCount = checked(_expenseCount + count);
            }

            public SpeciesOperatingResult ToResult() =>
                new SpeciesOperatingResult(SpeciesCode, CurrencyCode, _revenue, _feed,
                    _veterinary, _other, _saleCount, _expenseCount);
        }
    }
}