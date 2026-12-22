using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Immutable sale record for a traceable production lot.</summary>
    public sealed class PersistedProductionLotSale
    {
        public Guid SaleId { get; }
        public string FarmId { get; }
        public string LotId { get; }
        public SimulationTime SoldAt { get; }
        public decimal QuantitySold { get; }
        public decimal UnitPrice { get; }
        public decimal TotalPrice { get; }
        public string CurrencyCode { get; }
        public string ReferenceCode { get; }
        public Guid FinanceTransactionId { get; }

        public PersistedProductionLotSale(Guid saleId, string farmId, string lotId,
            SimulationTime soldAt, decimal quantitySold, decimal unitPrice, decimal totalPrice,
            string currencyCode, string referenceCode, Guid financeTransactionId)
        {
            SaleId = saleId;
            FarmId = farmId;
            LotId = lotId;
            SoldAt = soldAt;
            QuantitySold = quantitySold;
            UnitPrice = unitPrice;
            TotalPrice = totalPrice;
            CurrencyCode = currencyCode;
            ReferenceCode = referenceCode;
            FinanceTransactionId = financeTransactionId;
        }
    }
}
