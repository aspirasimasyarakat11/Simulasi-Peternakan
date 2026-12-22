using System;

namespace LivestockDynasty.Core
{
    public sealed class AnimalTradeRecord
    {
        public AnimalId AnimalId { get; }
        public string SpeciesCode { get; }
        public string BreedId { get; }
        public string SellerFarmId { get; }
        public string BuyerFarmId { get; }
        public decimal SalePrice { get; }
        public string CurrencyCode { get; }
        public SimulationTime TradedAt { get; }
        public string ReferenceCode { get; }

        internal AnimalTradeRecord(AnimalIdentity animal, string seller, string buyer,
            decimal price, string currency, SimulationTime at, string referenceCode)
        {
            AnimalId = animal.Id;
            SpeciesCode = animal.SpeciesCode;
            BreedId = animal.BreedId;
            SellerFarmId = seller;
            BuyerFarmId = buyer;
            SalePrice = price;
            CurrencyCode = currency;
            TradedAt = at;
            ReferenceCode = referenceCode;
        }
    }

    /// <summary>Settles an animal sale and transfers ownership without mutating immutable identity facts.</summary>
    public sealed class AnimalTradeService
    {
        public AnimalTradeRecord ExecuteSale(AnimalIdentity animal,
            AnimalLifecycle lifecycle, string sellerFarmId, string buyerFarmId,
            decimal salePrice, SimulationTime tradedAt,
            FarmFinanceLedger sellerLedger, FarmFinanceLedger buyerLedger,
            AnimalOwnershipLedger ownershipLedger, string referenceCode)
        {
            if (lifecycle == null) throw new ArgumentNullException(nameof(lifecycle));
            var trade = ExecuteSale(animal, lifecycle.Status, sellerFarmId, buyerFarmId,
                salePrice, tradedAt, sellerLedger, buyerLedger, ownershipLedger, referenceCode);
            lifecycle.MarkSold();
            return trade;
        }

        public AnimalTradeRecord ExecuteSale(AnimalIdentity animal,
            AnimalLifecycleStatus lifecycleStatus, string sellerFarmId,
            string buyerFarmId, decimal salePrice, SimulationTime tradedAt,
            FarmFinanceLedger sellerLedger, FarmFinanceLedger buyerLedger,
            AnimalOwnershipLedger ownershipLedger, string referenceCode)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (sellerLedger == null) throw new ArgumentNullException(nameof(sellerLedger));
            if (buyerLedger == null) throw new ArgumentNullException(nameof(buyerLedger));
            if (ownershipLedger == null) throw new ArgumentNullException(nameof(ownershipLedger));
            if (lifecycleStatus != AnimalLifecycleStatus.Alive)
                throw new InvalidOperationException("Only a living animal can be sold.");
            if (salePrice <= 0) throw new ArgumentOutOfRangeException(nameof(salePrice));
            if (string.IsNullOrWhiteSpace(referenceCode))
                throw new ArgumentException("Sale reference code is required.", nameof(referenceCode));
            if (sellerLedger == buyerLedger)
                throw new InvalidOperationException("Seller and buyer must use separate farm ledgers.");
            if (!string.Equals(sellerLedger.CurrencyCode, buyerLedger.CurrencyCode, StringComparison.Ordinal))
                throw new InvalidOperationException("Seller and buyer currencies must match.");
            if (buyerLedger.Balance < salePrice)
                throw new InvalidOperationException("Buyer has insufficient funds.");
            if (sellerLedger.Balance > decimal.MaxValue - salePrice)
                throw new OverflowException("Seller balance would overflow.");

            string buyerReference = referenceCode.Trim() + ":buyer";
            string sellerReference = referenceCode.Trim() + ":seller";
            if (HasReference(buyerLedger, buyerReference) || HasReference(sellerLedger, sellerReference))
                throw new InvalidOperationException("Sale finance reference already exists.");

            ownershipLedger.ValidateTransfer(animal.Id, sellerFarmId, buyerFarmId,
                tradedAt, referenceCode);

            buyerLedger.Spend(tradedAt, FinanceTransactionType.AnimalPurchase,
                salePrice, "Purchase " + animal.SpeciesCode + " — " + animal.BreedId,
                buyerReference);
            sellerLedger.Receive(tradedAt, FinanceTransactionType.AnimalSale,
                salePrice, "Sale " + animal.SpeciesCode + " — " + animal.BreedId,
                sellerReference);
            ownershipLedger.Transfer(animal.Id, sellerFarmId, buyerFarmId,
                tradedAt, referenceCode);

            return new AnimalTradeRecord(animal, sellerFarmId.Trim(), buyerFarmId.Trim(),
                salePrice, sellerLedger.CurrencyCode, tradedAt, referenceCode.Trim());
        }

        private static bool HasReference(FarmFinanceLedger ledger, string referenceCode)
        {
            foreach (var transaction in ledger.Transactions)
                if (string.Equals(transaction.ReferenceCode, referenceCode,
                    StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}