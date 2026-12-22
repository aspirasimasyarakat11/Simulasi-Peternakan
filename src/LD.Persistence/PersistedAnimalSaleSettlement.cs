using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Result of an atomically settled animal sale between two farms.</summary>
    public sealed class PersistedAnimalSaleSettlement
    {
        public Guid TransferId { get; }
        public Guid BuyerTransactionId { get; }
        public Guid SellerTransactionId { get; }
        public AnimalId AnimalId { get; }
        public string SellerFarmId { get; }
        public string BuyerFarmId { get; }
        public SimulationTime SettledAt { get; }
        public decimal SalePrice { get; }
        public string CurrencyCode { get; }
        public decimal BuyerBalanceAfter { get; }
        public decimal SellerBalanceAfter { get; }
        public string ReferenceCode { get; }

        public PersistedAnimalSaleSettlement(Guid transferId, Guid buyerTransactionId,
            Guid sellerTransactionId, AnimalId animalId, string sellerFarmId,
            string buyerFarmId, SimulationTime settledAt, decimal salePrice,
            string currencyCode, decimal buyerBalanceAfter, decimal sellerBalanceAfter,
            string referenceCode)
        {
            TransferId = transferId;
            BuyerTransactionId = buyerTransactionId;
            SellerTransactionId = sellerTransactionId;
            AnimalId = animalId;
            SellerFarmId = sellerFarmId;
            BuyerFarmId = buyerFarmId;
            SettledAt = settledAt;
            SalePrice = salePrice;
            CurrencyCode = currencyCode;
            BuyerBalanceAfter = buyerBalanceAfter;
            SellerBalanceAfter = sellerBalanceAfter;
            ReferenceCode = referenceCode;
        }
    }
}
