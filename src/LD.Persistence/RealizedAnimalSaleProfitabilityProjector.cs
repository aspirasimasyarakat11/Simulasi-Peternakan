using System;

namespace LivestockDynasty.Persistence
{
    /// <summary>Profitability derived from a completed, persisted animal-sale settlement.</summary>
    public sealed class RealizedAnimalSaleProfitabilityReport
    {
        public string AnimalId { get; }
        public string SellerFarmId { get; }
        public string BuyerFarmId { get; }
        public decimal RealizedSaleProceeds { get; }
        public decimal TotalRecordedCost { get; }
        public decimal NetRealizedMargin { get; }
        public decimal? ReturnOnRecordedCostPercent { get; }
        public string CurrencyCode { get; }
        public Guid TransferId { get; }
        public Guid SellerFinanceTransactionId { get; }
        public Guid BuyerFinanceTransactionId { get; }
        public string SaleReferenceCode { get; }

        internal RealizedAnimalSaleProfitabilityReport(string animalId, string sellerFarmId,
            string buyerFarmId, decimal proceeds, decimal totalCost, decimal margin,
            decimal? returnOnCost, string currencyCode, Guid transferId,
            Guid sellerTransactionId, Guid buyerTransactionId, string referenceCode)
        {
            AnimalId = animalId;
            SellerFarmId = sellerFarmId;
            BuyerFarmId = buyerFarmId;
            RealizedSaleProceeds = proceeds;
            TotalRecordedCost = totalCost;
            NetRealizedMargin = margin;
            ReturnOnRecordedCostPercent = returnOnCost;
            CurrencyCode = currencyCode;
            TransferId = transferId;
            SellerFinanceTransactionId = sellerTransactionId;
            BuyerFinanceTransactionId = buyerTransactionId;
            SaleReferenceCode = referenceCode;
        }
    }

    /// <summary>
    /// Computes realized margin only from a completed sale settlement. It deliberately
    /// does not substitute a market quote for actual proceeds or infer missing costs.
    /// </summary>
    public sealed class RealizedAnimalSaleProfitabilityProjector
    {
        public RealizedAnimalSaleProfitabilityReport Build(
            PersistedAnimalSaleSettlement settlement,
            AnimalFeedingGrowthReport feedingReport,
            decimal acquisitionCost, decimal veterinaryCost, decimal labourCost,
            decimal beddingAndUtilitiesCost, decimal transportAndMarketCost,
            decimal otherRecordedCost)
        {
            if (settlement == null) throw new ArgumentNullException(nameof(settlement));
            if (settlement.TransferId == Guid.Empty ||
                settlement.SellerTransactionId == Guid.Empty ||
                settlement.BuyerTransactionId == Guid.Empty)
                throw new InvalidOperationException("Sale settlement transaction identifiers are required.");
            if (string.IsNullOrWhiteSpace(settlement.SellerFarmId) ||
                string.IsNullOrWhiteSpace(settlement.BuyerFarmId) ||
                string.Equals(settlement.SellerFarmId, settlement.BuyerFarmId, StringComparison.Ordinal))
                throw new InvalidOperationException("Sale settlement must identify two different farms.");
            if (settlement.SalePrice <= 0m)
                throw new InvalidOperationException("Realized sale proceeds must be positive.");
            if (string.IsNullOrWhiteSpace(settlement.CurrencyCode) ||
                settlement.CurrencyCode.Trim().Length != 3)
                throw new InvalidOperationException("Sale settlement currency is invalid.");
            if (string.IsNullOrWhiteSpace(settlement.ReferenceCode))
                throw new InvalidOperationException("Sale settlement reference is required.");

            ValidateCost(acquisitionCost, nameof(acquisitionCost));
            ValidateCost(veterinaryCost, nameof(veterinaryCost));
            ValidateCost(labourCost, nameof(labourCost));
            ValidateCost(beddingAndUtilitiesCost, nameof(beddingAndUtilitiesCost));
            ValidateCost(transportAndMarketCost, nameof(transportAndMarketCost));
            ValidateCost(otherRecordedCost, nameof(otherRecordedCost));

            decimal feedCost = 0m;
            if (feedingReport != null)
            {
                if (!string.Equals(settlement.AnimalId.ToString(), feedingReport.AnimalId, StringComparison.Ordinal))
                    throw new InvalidOperationException("Feeding report belongs to a different animal.");
                if (feedingReport.CurrencyCode != null &&
                    !string.Equals(settlement.CurrencyCode.Trim(), feedingReport.CurrencyCode, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Feed cost currency does not match the settled sale.");
                feedCost = feedingReport.TotalOfferedFeedCost;
                ValidateCost(feedCost, nameof(feedingReport));
            }

            decimal totalCost = checked(acquisitionCost + feedCost + veterinaryCost +
                labourCost + beddingAndUtilitiesCost + transportAndMarketCost + otherRecordedCost);
            decimal margin = checked(settlement.SalePrice - totalCost);
            decimal? roi = totalCost > 0m
                ? decimal.Round(margin / totalCost * 100m, 2, MidpointRounding.AwayFromZero)
                : (decimal?)null;

            return new RealizedAnimalSaleProfitabilityReport(settlement.AnimalId.ToString(),
                settlement.SellerFarmId, settlement.BuyerFarmId, settlement.SalePrice,
                totalCost, margin, roi, settlement.CurrencyCode.Trim().ToUpperInvariant(),
                settlement.TransferId, settlement.SellerTransactionId,
                settlement.BuyerTransactionId, settlement.ReferenceCode);
        }

        private static void ValidateCost(decimal value, string name)
        {
            if (value < 0m) throw new ArgumentOutOfRangeException(name, "Recorded costs cannot be negative.");
        }
    }
}