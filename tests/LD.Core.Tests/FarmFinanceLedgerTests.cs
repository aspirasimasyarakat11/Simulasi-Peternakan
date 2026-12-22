using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class FarmFinanceLedgerTests
    {
        [Fact]
        public void RecordsIncomeAndExpensesWithRunningBalance()
        {
            var ledger = new FarmFinanceLedger("IDR", 1000000m, default);
            var income = ledger.Receive(default, FinanceTransactionType.AnimalSale, 500000m, "Sell one animal", "sale-001");
            var expense = ledger.Spend(default, FinanceTransactionType.FeedPurchase, 200000m, "Buy feed", "feed-001");

            Assert.Equal(1500000m, income.BalanceAfter);
            Assert.Equal(1300000m, expense.BalanceAfter);
            Assert.Equal(1300000m, ledger.Balance);
            Assert.Equal("IDR", ledger.CurrencyCode);
        }

        [Fact]
        public void RejectsOverspendingWithoutChangingBalance()
        {
            var ledger = new FarmFinanceLedger("IDR", 100m, default);
            Assert.Throws<InvalidOperationException>(() =>
                ledger.Spend(default, FinanceTransactionType.FeedPurchase, 101m, "Too expensive"));
            Assert.Equal(100m, ledger.Balance);
            Assert.Single(ledger.Transactions);
            Assert.Equal(FinanceTransactionType.OpeningBalance, ledger.Transactions[0].Type);
        }

        [Fact]
        public void RejectsDuplicateReferenceAndWrongTransactionDirection()
        {
            var ledger = new FarmFinanceLedger("IDR", 100m, default);
            ledger.Receive(default, FinanceTransactionType.AnimalSale, 20m, "Sale", "ref-1");
            Assert.Throws<InvalidOperationException>(() =>
                ledger.Receive(default, FinanceTransactionType.AnimalSale, 20m, "Duplicate", "REF-1"));
            Assert.Throws<ArgumentException>(() =>
                ledger.Spend(default, FinanceTransactionType.AnimalSale, 1m, "Wrong direction"));
        }

        [Fact]
        public void RejectsNegativeOpeningBalance()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FarmFinanceLedger("IDR", -1m, default));
        }
    }
}