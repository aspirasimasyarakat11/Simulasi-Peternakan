using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>Single-currency append-only cash ledger. Debt and asset valuation are tracked separately.</summary>
    public sealed class FarmFinanceLedger
    {
        private readonly List<FinanceTransaction> _transactions = new List<FinanceTransaction>();
        private readonly HashSet<string> _referenceCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public string CurrencyCode { get; }
        public decimal Balance { get; private set; }
        public IReadOnlyList<FinanceTransaction> Transactions => _transactions.AsReadOnly();

        public FarmFinanceLedger(string currencyCode, decimal openingBalance, SimulationTime createdAt)
        {
            if (string.IsNullOrWhiteSpace(currencyCode))
                throw new ArgumentException("Currency code is required.", nameof(currencyCode));
            if (openingBalance < 0) throw new ArgumentOutOfRangeException(nameof(openingBalance));
            CurrencyCode = currencyCode.Trim().ToUpperInvariant();
            Balance = openingBalance;
            if (openingBalance > 0)
            {
                var opening = new FinanceTransaction(createdAt, FinanceTransactionType.OpeningBalance,
                    openingBalance, CurrencyCode, "Opening balance");
                opening.BalanceAfter = Balance;
                _transactions.Add(opening);
            }
        }

        public FinanceTransaction Receive(SimulationTime at, FinanceTransactionType type,
            decimal amount, string description, string referenceCode = null)
        {
            if (!IsIncome(type)) throw new ArgumentException("Transaction type is not an income category.", nameof(type));
            return Apply(at, type, amount, description, referenceCode, true);
        }

        public FinanceTransaction Spend(SimulationTime at, FinanceTransactionType type,
            decimal amount, string description, string referenceCode = null)
        {
            if (!IsExpense(type)) throw new ArgumentException("Transaction type is not an expense category.", nameof(type));
            return Apply(at, type, amount, description, referenceCode, false);
        }

        private FinanceTransaction Apply(SimulationTime at, FinanceTransactionType type,
            decimal amount, string description, string referenceCode, bool income)
        {
            var transaction = new FinanceTransaction(at, type, amount, CurrencyCode, description, referenceCode);
            if (!income && amount > Balance)
                throw new InvalidOperationException("Insufficient farm funds.");
            if (!string.IsNullOrWhiteSpace(referenceCode) && _referenceCodes.Contains(referenceCode.Trim()))
                throw new InvalidOperationException("Reference code has already been used.");

            decimal nextBalance = income ? checked(Balance + amount) : checked(Balance - amount);
            transaction.BalanceAfter = nextBalance;
            Balance = nextBalance;
            _transactions.Add(transaction);
            if (!string.IsNullOrWhiteSpace(referenceCode)) _referenceCodes.Add(referenceCode.Trim());
            return transaction;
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