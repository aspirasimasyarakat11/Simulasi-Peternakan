using System;
using System.Collections.Generic;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class FarmEconomicDashboardProjectorTests
    {
        private static PersistedFinanceTransaction Entry(long sequence, long hour,
            FinanceTransactionType type, decimal amount, decimal balance, string currency = "IDR")
        {
            return new PersistedFinanceTransaction(sequence, Guid.NewGuid(),
                new SimulationTime(hour), type, amount, currency, type.ToString(),
                "REF-" + sequence, balance);
        }

        [Fact]
        public void ProjectsWindowCashFlowAndSeparatesFinancingFromOperatingNet()
        {
            var entries = new List<PersistedFinanceTransaction>
            {
                Entry(1, 0, FinanceTransactionType.OpeningBalance, 10000000m, 10000000m),
                Entry(2, 5, FinanceTransactionType.AnimalSale, 3000000m, 13000000m),
                Entry(3, 8, FinanceTransactionType.FeedPurchase, 1000000m, 12000000m),
                Entry(4, 10, FinanceTransactionType.LoanDisbursement, 5000000m, 17000000m),
                Entry(5, 12, FinanceTransactionType.LoanRepayment, 500000m, 16500000m),
                Entry(6, 30, FinanceTransactionType.OtherIncome, 900000m, 17400000m)
            };

            var result = new FarmEconomicDashboardProjector().Build("farm-a", entries, 4, 15);

            Assert.Equal(10000000m, result.OpeningCashBalance);
            Assert.Equal(16500000m, result.ClosingCashBalance);
            Assert.Equal(8000000m, result.Income);
            Assert.Equal(1500000m, result.Expenses);
            Assert.Equal(6500000m, result.NetCashFlow);
            Assert.Equal(3000000m, result.OperatingIncome);
            Assert.Equal(1000000m, result.OperatingExpenses);
            Assert.Equal(2000000m, result.OperatingNet);
            Assert.Equal(5000000m, result.FinancingInflows);
            Assert.Equal(500000m, result.FinancingOutflows);
            Assert.Equal(4, result.TransactionCount);
            Assert.Equal(3000000m, result.IncomeByType[FinanceTransactionType.AnimalSale]);
        }

        [Fact]
        public void RejectsBrokenSequenceMixedCurrencyAndUnreconciledBalance()
        {
            var brokenSequence = new List<PersistedFinanceTransaction>
            {
                Entry(1, 0, FinanceTransactionType.OpeningBalance, 100m, 100m),
                Entry(3, 1, FinanceTransactionType.OtherIncome, 10m, 110m)
            };
            Assert.Throws<InvalidOperationException>(() =>
                new FarmEconomicDashboardProjector().Build("farm-a", brokenSequence, 0, 10));

            var mixedCurrency = new List<PersistedFinanceTransaction>
            {
                Entry(1, 0, FinanceTransactionType.OpeningBalance, 100m, 100m),
                Entry(2, 1, FinanceTransactionType.OtherIncome, 10m, 110m, "USD")
            };
            Assert.Throws<InvalidOperationException>(() =>
                new FarmEconomicDashboardProjector().Build("farm-a", mixedCurrency, 0, 10));

            var wrongBalance = new List<PersistedFinanceTransaction>
            {
                Entry(1, 0, FinanceTransactionType.OpeningBalance, 100m, 100m),
                Entry(2, 1, FinanceTransactionType.OtherIncome, 10m, 120m)
            };
            Assert.Throws<InvalidOperationException>(() =>
                new FarmEconomicDashboardProjector().Build("farm-a", wrongBalance, 0, 10));
        }


        [Fact]
        public void UsesLastKnownBalanceWhenWindowContainsNoTransactions()
        {
            var entries = new List<PersistedFinanceTransaction>
            {
                Entry(1, 0, FinanceTransactionType.OpeningBalance, 1000m, 1000m),
                Entry(2, 2, FinanceTransactionType.FeedPurchase, 400m, 600m),
                Entry(3, 12, FinanceTransactionType.OtherIncome, 200m, 800m)
            };

            var result = new FarmEconomicDashboardProjector().Build("farm-a", entries, 5, 10);

            Assert.Equal(600m, result.OpeningCashBalance);
            Assert.Equal(600m, result.ClosingCashBalance);
            Assert.Equal(0m, result.NetCashFlow);
            Assert.Equal(0, result.TransactionCount);
        }

        [Fact]
        public void RejectsInvalidWindowAndEmptyLedger()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new FarmEconomicDashboardProjector().Build("farm-a",
                    new List<PersistedFinanceTransaction>(), 10, 1));
            Assert.Throws<InvalidOperationException>(() =>
                new FarmEconomicDashboardProjector().Build("farm-a",
                    new List<PersistedFinanceTransaction>(), 0, 10));
        }
    }
}