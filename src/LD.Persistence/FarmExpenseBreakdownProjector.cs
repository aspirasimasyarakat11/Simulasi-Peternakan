using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Separates recorded direct feed/veterinary expenses from farm-level expenses
    /// that are not safely attributable to a species or individual animal.
    /// </summary>
    public sealed class FarmExpenseBreakdown
    {
        public string FarmId { get; }
        public string CurrencyCode { get; }
        public long WindowStartHour { get; }
        public long WindowEndHour { get; }
        public decimal DirectFeedAndVeterinaryCosts { get; }
        public decimal SharedOrUnattributedFarmCosts { get; }
        public decimal TotalRecordedExpenses { get; }
        public IReadOnlyDictionary<FinanceTransactionType, decimal> SharedOrUnattributedByType { get; }

        internal FarmExpenseBreakdown(FarmEconomicDashboardSnapshot source,
            decimal directCosts, decimal unattributedCosts,
            IDictionary<FinanceTransactionType, decimal> byType)
        {
            FarmId = source.FarmId;
            CurrencyCode = source.CurrencyCode;
            WindowStartHour = source.WindowStartHour;
            WindowEndHour = source.WindowEndHour;
            DirectFeedAndVeterinaryCosts = directCosts;
            SharedOrUnattributedFarmCosts = unattributedCosts;
            TotalRecordedExpenses = checked(directCosts + unattributedCosts);
            SharedOrUnattributedByType =
                new ReadOnlyDictionary<FinanceTransactionType, decimal>(
                    new Dictionary<FinanceTransactionType, decimal>(byType));
        }
    }

    /// <summary>
    /// Reports expenses from the persisted farm ledger without inventing allocations.
    /// Only feed and veterinary entries are classified as direct species-operating costs;
    /// all other recorded expense types remain farm-level and unattributed.
    /// </summary>
    public sealed class FarmExpenseBreakdownProjector
    {
        public FarmExpenseBreakdown Build(FarmEconomicDashboardSnapshot source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));

            decimal direct = 0m;
            decimal unattributed = 0m;
            var byType = new Dictionary<FinanceTransactionType, decimal>();
            foreach (var pair in source.ExpensesByType)
            {
                if (pair.Key == FinanceTransactionType.FeedPurchase ||
                    pair.Key == FinanceTransactionType.Veterinary)
                {
                    direct = checked(direct + pair.Value);
                }
                else
                {
                    unattributed = checked(unattributed + pair.Value);
                    byType.Add(pair.Key, pair.Value);
                }
            }

            if (checked(direct + unattributed) != source.Expenses)
                throw new InvalidOperationException(
                    "Expense categories do not reconcile with the farm dashboard total.");

            return new FarmExpenseBreakdown(source, direct, unattributed, byType);
        }
    }
}
