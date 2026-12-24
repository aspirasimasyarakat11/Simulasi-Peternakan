using System;
using System.Collections.Generic;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class FarmExpenseBreakdownProjectorTests
    {
        private static PersistedFinanceTransaction Entry(long sequence, long hour,
            FinanceTransactionType type, decimal amount, decimal balance)
        {
            return new PersistedFinanceTransaction(sequence, Guid.NewGuid(),
                new SimulationTime(hour), type, amount, "IDR", type.ToString(),
                "EXP-" + sequence, balance);
        }

        [Fact]
        public void KeepsFeedAndVeterinaryDirectAndLeavesOtherCostsAtFarmLevel()
        {
            var ledger = new List<PersistedFinanceTransaction>
            {
                Entry(1, 0, FinanceTransactionType.OpeningBalance, 100000m, 100000m),
                Entry(2, 1, FinanceTransactionType.FeedPurchase, 12000m, 88000m),
                Entry(3, 2, FinanceTransactionType.Veterinary, 3000m, 85000m),
                Entry(4, 3, FinanceTransactionType.StaffWages, 8000m, 77000m),
                Entry(5, 4, FinanceTransactionType.OperatingCost, 2000m, 75000m),
                Entry(6, 5, FinanceTransactionType.Construction, 10000m, 65000m),
                Entry(7, 6, FinanceTransactionType.OtherExpense, 500m, 64500m)
            };

            var dashboard = new FarmEconomicDashboardProjector().Build("farm-a", ledger, 0, 10);
            var result = new FarmExpenseBreakdownProjector().Build(dashboard);

            Assert.Equal(15000m, result.DirectFeedAndVeterinaryCosts);
            Assert.Equal(20500m, result.SharedOrUnattributedFarmCosts);
            Assert.Equal(35500m, result.TotalRecordedExpenses);
            Assert.Equal(8000m, result.SharedOrUnattributedByType[FinanceTransactionType.StaffWages]);
            Assert.Equal(10000m, result.SharedOrUnattributedByType[FinanceTransactionType.Construction]);
            Assert.DoesNotContain(FinanceTransactionType.FeedPurchase,
                result.SharedOrUnattributedByType.Keys);
            Assert.DoesNotContain(FinanceTransactionType.Veterinary,
                result.SharedOrUnattributedByType.Keys);
        }

        [Fact]
        public void EmptyExpenseWindowProducesZeroBreakdown()
        {
            var ledger = new List<PersistedFinanceTransaction>
            {
                Entry(1, 0, FinanceTransactionType.OpeningBalance, 1000m, 1000m),
                Entry(2, 1, FinanceTransactionType.StaffWages, 100m, 900m)
            };

            var dashboard = new FarmEconomicDashboardProjector().Build("farm-a", ledger, 2, 5);
            var result = new FarmExpenseBreakdownProjector().Build(dashboard);

            Assert.Equal(0m, result.DirectFeedAndVeterinaryCosts);
            Assert.Equal(0m, result.SharedOrUnattributedFarmCosts);
            Assert.Equal(0m, result.TotalRecordedExpenses);
            Assert.Empty(result.SharedOrUnattributedByType);
        }
    }
}
