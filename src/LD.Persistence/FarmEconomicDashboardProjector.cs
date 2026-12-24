using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Windowed cash-flow snapshot for one farm; asset values and debt balances are separate.</summary>
    public sealed class FarmEconomicDashboardSnapshot
    {
        public string FarmId { get; }
        public string CurrencyCode { get; }
        public long WindowStartHour { get; }
        public long WindowEndHour { get; }
        public decimal OpeningCashBalance { get; }
        public decimal ClosingCashBalance { get; }
        public decimal Income { get; }
        public decimal Expenses { get; }
        public decimal NetCashFlow { get; }
        public decimal OperatingIncome { get; }
        public decimal OperatingExpenses { get; }
        public decimal OperatingNet { get; }
        public decimal FinancingInflows { get; }
        public decimal FinancingOutflows { get; }
        public int TransactionCount { get; }
        public IReadOnlyDictionary<FinanceTransactionType, decimal> IncomeByType { get; }
        public IReadOnlyDictionary<FinanceTransactionType, decimal> ExpensesByType { get; }

        internal FarmEconomicDashboardSnapshot(string farmId, string currencyCode,
            long start, long end, decimal opening, decimal closing,
            decimal income, decimal expenses, decimal operatingIncome,
            decimal operatingExpenses, decimal financingInflows,
            decimal financingOutflows, int count,
            IDictionary<FinanceTransactionType, decimal> incomeByType,
            IDictionary<FinanceTransactionType, decimal> expensesByType)
        {
            FarmId = farmId;
            CurrencyCode = currencyCode;
            WindowStartHour = start;
            WindowEndHour = end;
            OpeningCashBalance = opening;
            ClosingCashBalance = closing;
            Income = income;
            Expenses = expenses;
            NetCashFlow = checked(income - expenses);
            OperatingIncome = operatingIncome;
            OperatingExpenses = operatingExpenses;
            OperatingNet = checked(operatingIncome - operatingExpenses);
            FinancingInflows = financingInflows;
            FinancingOutflows = financingOutflows;
            TransactionCount = count;
            IncomeByType = new ReadOnlyDictionary<FinanceTransactionType, decimal>(
                new Dictionary<FinanceTransactionType, decimal>(incomeByType));
            ExpensesByType = new ReadOnlyDictionary<FinanceTransactionType, decimal>(
                new Dictionary<FinanceTransactionType, decimal>(expensesByType));
        }
    }

    /// <summary>
    /// Projects a dashboard from the farm's persisted append-only cash ledger.
    /// Loan movements are shown as financing flows and excluded from operating net.
    /// No animal or building asset valuation is inferred from cash transactions.
    /// </summary>
    public sealed class FarmEconomicDashboardProjector
    {
        public FarmEconomicDashboardSnapshot Build(string farmId,
            IReadOnlyList<PersistedFinanceTransaction> entries,
            long windowStartHour, long windowEndHour)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            if (windowStartHour < 0 || windowEndHour < windowStartHour)
                throw new ArgumentOutOfRangeException(nameof(windowEndHour), "Dashboard window must be a valid non-negative interval.");

            string currency = null;
            long previousSequence = 0;
            long previousHour = 0;
            decimal previousBalance = 0m;
            bool hasOpening = false;
            var transactionIds = new HashSet<Guid>();
            decimal openingBalance = 0m;
            decimal closingBalance = 0m;
            bool hasWindowBalance = false;
            decimal income = 0m, expenses = 0m, operatingIncome = 0m,
                operatingExpenses = 0m, financingInflows = 0m, financingOutflows = 0m;
            int count = 0;
            var incomeByType = new Dictionary<FinanceTransactionType, decimal>();
            var expensesByType = new Dictionary<FinanceTransactionType, decimal>();

            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry == null) throw new InvalidOperationException("Finance ledger contains a null entry.");
                if (entry.EntrySequence != previousSequence + 1)
                    throw new InvalidOperationException("Finance ledger sequence is incomplete or out of order.");
                if (entry.TransactionId == Guid.Empty || !transactionIds.Add(entry.TransactionId))
                    throw new InvalidOperationException("Finance ledger contains a missing or duplicate transaction ID.");
                if (string.IsNullOrWhiteSpace(entry.CurrencyCode))
                    throw new InvalidOperationException("Finance ledger currency is missing.");
                if (currency == null) currency = entry.CurrencyCode;
                else if (!string.Equals(currency, entry.CurrencyCode, StringComparison.Ordinal))
                    throw new InvalidOperationException("Farm finance ledger contains mixed currencies.");
                if (entry.RecordedAt.TotalHours < previousHour)
                    throw new InvalidOperationException("Finance ledger timestamps are not chronological.");
                if (entry.Amount < 0m)
                    throw new InvalidOperationException("Finance ledger contains a negative transaction amount.");

                decimal expectedBalance;
                if (entry.Type == FinanceTransactionType.OpeningBalance)
                {
                    if (hasOpening || entry.EntrySequence != 1)
                        throw new InvalidOperationException("Opening balance must be the first and only opening entry.");
                    expectedBalance = entry.Amount;
                    hasOpening = true;
                }
                else if (IsIncome(entry.Type))
                    expectedBalance = checked(previousBalance + entry.Amount);
                else if (IsExpense(entry.Type))
                {
                    if (entry.Amount > previousBalance)
                        throw new InvalidOperationException("Finance ledger contains an expense beyond the available balance.");
                    expectedBalance = checked(previousBalance - entry.Amount);
                }
                else
                    throw new InvalidOperationException("Finance ledger contains an unsupported transaction type.");

                if (entry.BalanceAfter != expectedBalance)
                    throw new InvalidOperationException("Finance ledger balance does not reconcile with its transactions.");

                if (entry.Type == FinanceTransactionType.OpeningBalance)
                {
                    if (entry.RecordedAt.TotalHours <= windowStartHour)
                        openingBalance = entry.BalanceAfter;
                    if (entry.RecordedAt.TotalHours <= windowEndHour)
                    {
                        closingBalance = entry.BalanceAfter;
                        hasWindowBalance = true;
                    }
                }
                else if (entry.RecordedAt.TotalHours < windowStartHour)
                {
                    openingBalance = entry.BalanceAfter;
                    closingBalance = entry.BalanceAfter;
                    hasWindowBalance = true;
                }
                else if (entry.RecordedAt.TotalHours <= windowEndHour)
                {
                    if (!hasWindowBalance)
                    {
                        closingBalance = previousBalance;
                        hasWindowBalance = true;
                    }
                    count++;
                    if (IsIncome(entry.Type))
                    {
                        income = checked(income + entry.Amount);
                        Add(incomeByType, entry.Type, entry.Amount);
                        if (entry.Type == FinanceTransactionType.LoanDisbursement)
                            financingInflows = checked(financingInflows + entry.Amount);
                        else operatingIncome = checked(operatingIncome + entry.Amount);
                    }
                    else if (IsExpense(entry.Type))
                    {
                        expenses = checked(expenses + entry.Amount);
                        Add(expensesByType, entry.Type, entry.Amount);
                        if (entry.Type == FinanceTransactionType.LoanRepayment)
                            financingOutflows = checked(financingOutflows + entry.Amount);
                        else operatingExpenses = checked(operatingExpenses + entry.Amount);
                    }
                    closingBalance = entry.BalanceAfter;
                }

                previousSequence = entry.EntrySequence;
                previousHour = entry.RecordedAt.TotalHours;
                previousBalance = entry.BalanceAfter;
            }

            if (entries.Count == 0)
                throw new InvalidOperationException("A farm finance ledger must contain its opening balance before a dashboard can be built.");
            if (!hasOpening)
                throw new InvalidOperationException("A farm finance ledger must contain an opening balance.");
            if (!hasWindowBalance)
                closingBalance = openingBalance;

            return new FarmEconomicDashboardSnapshot(farmId.Trim(), currency,
                windowStartHour, windowEndHour, openingBalance, closingBalance,
                income, expenses, operatingIncome, operatingExpenses,
                financingInflows, financingOutflows, count, incomeByType, expensesByType);
        }

        private static void Add(IDictionary<FinanceTransactionType, decimal> totals,
            FinanceTransactionType type, decimal amount)
        {
            decimal current;
            totals.TryGetValue(type, out current);
            totals[type] = checked(current + amount);
        }

        private static bool IsIncome(FinanceTransactionType type) =>
            type == FinanceTransactionType.AnimalSale ||
            type == FinanceTransactionType.ProductionSale ||
            type == FinanceTransactionType.LoanDisbursement ||
            type == FinanceTransactionType.OtherIncome;

        private static bool IsExpense(FinanceTransactionType type) =>
            type == FinanceTransactionType.AnimalPurchase ||
            type == FinanceTransactionType.FeedPurchase ||
            type == FinanceTransactionType.Construction ||
            type == FinanceTransactionType.Equipment ||
            type == FinanceTransactionType.StaffWages ||
            type == FinanceTransactionType.Veterinary ||
            type == FinanceTransactionType.Research ||
            type == FinanceTransactionType.Competition ||
            type == FinanceTransactionType.LoanRepayment ||
            type == FinanceTransactionType.Tax ||
            type == FinanceTransactionType.OperatingCost ||
            type == FinanceTransactionType.OtherExpense;
    }
}