using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Auditable animal margin based on an indicative quote or a completed sale settlement.</summary>
    public sealed class AnimalProfitabilityReport
    {
        public string AnimalId { get; }
        public string CurrencyCode { get; }
        public decimal SaleValue { get; }
        public decimal AcquisitionCost { get; }
        public decimal FeedCost { get; }
        public decimal VeterinaryCost { get; }
        public decimal LabourCost { get; }
        public decimal BeddingAndUtilitiesCost { get; }
        public decimal TransportAndMarketCost { get; }
        public decimal OtherRecordedCost { get; }
        public decimal TotalCost { get; }
        public decimal NetMargin { get; }
        public decimal? ReturnOnCostPercent { get; }
        public string MarketQuoteId { get; }
        public string MarketSourceReference { get; }
        public string SaleSettlementId { get; }
        public string SellerFarmId { get; }
        public string SaleReferenceCode { get; }
        public bool IsSettledSale => !string.IsNullOrWhiteSpace(SaleSettlementId);

        internal AnimalProfitabilityReport(string animalId, string currencyCode,
            decimal saleValue, decimal acquisitionCost, decimal feedCost,
            decimal veterinaryCost, decimal labourCost, decimal beddingAndUtilitiesCost,
            decimal transportAndMarketCost, decimal otherRecordedCost,
            decimal totalCost, decimal netMargin, decimal? returnOnCostPercent,
            string marketQuoteId, string marketSourceReference,
            string saleSettlementId = null, string sellerFarmId = null, string saleReferenceCode = null)
        {
            AnimalId = animalId;
            CurrencyCode = currencyCode;
            SaleValue = saleValue;
            AcquisitionCost = acquisitionCost;
            FeedCost = feedCost;
            VeterinaryCost = veterinaryCost;
            LabourCost = labourCost;
            BeddingAndUtilitiesCost = beddingAndUtilitiesCost;
            TransportAndMarketCost = transportAndMarketCost;
            OtherRecordedCost = otherRecordedCost;
            TotalCost = totalCost;
            NetMargin = netMargin;
            ReturnOnCostPercent = returnOnCostPercent;
            MarketQuoteId = marketQuoteId;
            MarketSourceReference = marketSourceReference;
            SaleSettlementId = saleSettlementId;
            SellerFarmId = sellerFarmId;
            SaleReferenceCode = saleReferenceCode;
        }
    }

    /// <summary>Calculates an auditable per-animal margin without inventing missing costs or revenue.</summary>
    public sealed class AnimalProfitabilityEngine
    {
        public AnimalProfitabilityReport Build(string animalId, AnimalMarketValuation saleValuation,
            AnimalFeedingGrowthReport feedingReport, string currencyCode, decimal acquisitionCost,
            decimal veterinaryCost, decimal labourCost, decimal beddingAndUtilitiesCost,
            decimal transportAndMarketCost, decimal otherRecordedCost)
        {
            if (saleValuation == null) throw new ArgumentNullException(nameof(saleValuation));
            if (!string.Equals(animalId, saleValuation.AnimalId.ToString(), StringComparison.Ordinal))
                throw new InvalidOperationException("Sale valuation belongs to a different animal.");
            if (!string.Equals(currencyCode, saleValuation.CurrencyCode, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Sale valuation currency does not match the profitability report.");

            return BuildCore(animalId, saleValuation.FinalValue, feedingReport, currencyCode,
                acquisitionCost, veterinaryCost, labourCost, beddingAndUtilitiesCost,
                transportAndMarketCost, otherRecordedCost, saleValuation.QuoteId,
                saleValuation.SourceReference, null, null, null);
        }

        /// <summary>Builds realized margin from a completed durable animal-sale settlement.</summary>
        public AnimalProfitabilityReport BuildFromSettlement(PersistedAnimalSaleSettlement settlement,
            AnimalFeedingGrowthReport feedingReport, decimal acquisitionCost,
            decimal veterinaryCost, decimal labourCost, decimal beddingAndUtilitiesCost,
            decimal transportAndMarketCost, decimal otherRecordedCost)
        {
            if (settlement == null) throw new ArgumentNullException(nameof(settlement));
            if (settlement.SalePrice <= 0m)
                throw new InvalidOperationException("A settled sale must have a positive sale price.");

            return BuildCore(settlement.AnimalId.ToString(), settlement.SalePrice,
                feedingReport, settlement.CurrencyCode, acquisitionCost, veterinaryCost,
                labourCost, beddingAndUtilitiesCost, transportAndMarketCost, otherRecordedCost,
                null, null, settlement.TransferId.ToString("D"), settlement.SellerFarmId,
                settlement.ReferenceCode);
        }

        private static AnimalProfitabilityReport BuildCore(string animalId, decimal saleValue,
            AnimalFeedingGrowthReport feedingReport, string currencyCode,
            decimal acquisitionCost, decimal veterinaryCost, decimal labourCost,
            decimal beddingAndUtilitiesCost, decimal transportAndMarketCost,
            decimal otherRecordedCost, string quoteId, string sourceReference,
            string settlementId, string sellerFarmId, string saleReferenceCode)
        {
            if (string.IsNullOrWhiteSpace(animalId))
                throw new ArgumentException("Animal ID is required.", nameof(animalId));
            if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
                throw new ArgumentException("A three-letter currency code is required.", nameof(currencyCode));
            if (saleValue <= 0m) throw new ArgumentOutOfRangeException(nameof(saleValue));

            ValidateCost(acquisitionCost, nameof(acquisitionCost));
            ValidateCost(veterinaryCost, nameof(veterinaryCost));
            ValidateCost(labourCost, nameof(labourCost));
            ValidateCost(beddingAndUtilitiesCost, nameof(beddingAndUtilitiesCost));
            ValidateCost(transportAndMarketCost, nameof(transportAndMarketCost));
            ValidateCost(otherRecordedCost, nameof(otherRecordedCost));

            decimal feedCost = 0m;
            if (feedingReport != null)
            {
                if (!string.Equals(animalId, feedingReport.AnimalId, StringComparison.Ordinal))
                    throw new InvalidOperationException("Feeding report belongs to a different animal.");
                if (feedingReport.CurrencyCode != null &&
                    !string.Equals(currencyCode.Trim(), feedingReport.CurrencyCode, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Feed cost currency does not match the profitability report.");
                feedCost = feedingReport.TotalOfferedFeedCost;
                ValidateCost(feedCost, nameof(feedingReport));
            }

            decimal totalCost = checked(acquisitionCost + feedCost + veterinaryCost +
                labourCost + beddingAndUtilitiesCost + transportAndMarketCost + otherRecordedCost);
            decimal netMargin = checked(saleValue - totalCost);
            decimal? returnOnCost = totalCost > 0m
                ? decimal.Round(netMargin / totalCost * 100m, 2, MidpointRounding.AwayFromZero)
                : (decimal?)null;

            return new AnimalProfitabilityReport(animalId, currencyCode.Trim().ToUpperInvariant(),
                saleValue, acquisitionCost, feedCost, veterinaryCost, labourCost,
                beddingAndUtilitiesCost, transportAndMarketCost, otherRecordedCost,
                totalCost, netMargin, returnOnCost, quoteId, sourceReference,
                settlementId, sellerFarmId, saleReferenceCode);
        }

        private static void ValidateCost(decimal value, string name)
        {
            if (value < 0m) throw new ArgumentOutOfRangeException(name, "Recorded costs cannot be negative.");
        }
    }
}