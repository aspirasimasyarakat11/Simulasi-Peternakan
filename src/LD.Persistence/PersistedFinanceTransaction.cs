using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Immutable persisted view of one farm finance ledger entry.</summary>
    public sealed class PersistedFinanceTransaction
    {
        public long EntrySequence { get; }
        public Guid TransactionId { get; }
        public SimulationTime RecordedAt { get; }
        public FinanceTransactionType Type { get; }
        public decimal Amount { get; }
        public string CurrencyCode { get; }
        public string Description { get; }
        public string ReferenceCode { get; }
        public decimal BalanceAfter { get; }

        public PersistedFinanceTransaction(long entrySequence, Guid transactionId,
            SimulationTime recordedAt, FinanceTransactionType type, decimal amount,
            string currencyCode, string description, string referenceCode, decimal balanceAfter)
        {
            EntrySequence = entrySequence;
            TransactionId = transactionId;
            RecordedAt = recordedAt;
            Type = type;
            Amount = amount;
            CurrencyCode = currencyCode;
            Description = description;
            ReferenceCode = referenceCode;
            BalanceAfter = balanceAfter;
        }
    }
}
