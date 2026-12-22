using System;

namespace LivestockDynasty.Core
{
    public sealed class FinanceTransaction
    {
        public Guid TransactionId { get; }
        public SimulationTime RecordedAt { get; }
        public FinanceTransactionType Type { get; }
        public decimal Amount { get; }
        public string CurrencyCode { get; }
        public string Description { get; }
        public string ReferenceCode { get; }
        public decimal BalanceAfter { get; internal set; }

        public FinanceTransaction(SimulationTime recordedAt, FinanceTransactionType type,
            decimal amount, string currencyCode, string description, string referenceCode = null)
        {
            if (!Enum.IsDefined(typeof(FinanceTransactionType), type))
                throw new ArgumentOutOfRangeException(nameof(type));
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), "Transaction amount must be positive.");
            if (string.IsNullOrWhiteSpace(currencyCode))
                throw new ArgumentException("Currency code is required.", nameof(currencyCode));
            if (string.IsNullOrWhiteSpace(description))
                throw new ArgumentException("Description is required.", nameof(description));

            TransactionId = Guid.NewGuid();
            RecordedAt = recordedAt;
            Type = type;
            Amount = amount;
            CurrencyCode = currencyCode.Trim().ToUpperInvariant();
            Description = description.Trim();
            ReferenceCode = referenceCode == null ? null : referenceCode.Trim();
        }
    }
}