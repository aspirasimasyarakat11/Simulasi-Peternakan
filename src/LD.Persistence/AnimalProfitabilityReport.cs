using System;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Realized/estimated animal-level margin from an observed market valuation and
    /// explicitly supplied, recorded cost totals. Feed cost is sourced from the feeding report.
    /// </summary>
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

        internal AnimalProfitabilityReport(string animalId, string currencyCode,
            decimal saleValue, decimal acquisitionCost, decimal feedCost,
            decimal veterinaryCost, decimal labourCost, decimal beddingAndUtilitiesCost,
            decimal transportAndMarketCost, decimal otherRecordedCost,
            decimal totalCost, decimal netMargin, decimal? returnOnCostPercent,
            string marketQuoteId, string marketSourceReference)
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
        }
    }

    /// <summary>Calculates an auditable per-animal margin without inventing missing costs or revenue.</summary>
    public sealed class AnimalProfitabilityEngine
    {
        public AnimalProfitabilityReport Build(string animalId,
            LivestockDynasty.Core.AnimalMarketValuation saleValuation,
            AnimalFeedingGrowthReport feedingReport,
            string currencyCode, decimal acquisitionCost,
            decimal veterinaryCost, decimal labourCost,
            decimal beddingAndUtilitiesCost, decimal transportAndMarketCost,
            decimal otherRecordedCost)
        {
            if (string.IsNullOrWhiteSpace(animalId))
                throw new ArgumentException("Animal ID is required.", nameof(animalId));
            if (saleValuation == null) throw new ArgumentNullException(nameof(saleValuation));
            if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
                throw new ArgumentException("A three-letter currency code is required.", nameof(currencyCode));
            if (!string.Equals(animalId.Trim(), saleValuation.AnimalId.ToString(), StringComparison.Ordinal))
                throw new InvalidOperationException("Sale valuation belongs to a different animal.");
            if (!string.Equals(currencyCode.Trim(), saleValuation.CurrencyCode, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Sale valuation currency does not match the profitability report.");

            ValidateCost(acquisitionCost, nameof(acquisitionCost));
            ValidateCost(veterinaryCost, nameof(veterinaryCost));
            ValidateCost(labourCost, nameof(labourCost));
            ValidateCost(beddingAndUtilitiesCost, nameof(beddingAndUtilitiesCost));
            ValidateCost(transportAndMarketCost, nameof(transportAndMarketCost));
            ValidateCost(otherRecordedCost, nameof(otherRecordedCost));

            decimal feedCost = 0m;
            if (feedingReport != null)
            {
                if (!string.Equals(animalId.Trim(), feedingReport.AnimalId, StringComparison.Ordinal))
                    throw new InvalidOperationException("Feeding report belongs to a different animal.");
                if (feedingReport.CurrencyCode != null &&
                    !string.Equals(currencyCode.Trim(), feedingReport.CurrencyCode, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Feed cost currency does not match the profitability report.");
                feedCost = feedingReport.TotalOfferedFeedCost;
                ValidateCost(feedCost, nameof(feedingReport));
            }

            decimal totalCost = checked(acquisitionCost + feedCost + veterinaryCost +
                labourCost + beddingAndUtilitiesCost + transportAndMarketCost + otherRecordedCost);
            decimal netMargin = checked(saleValuation.FinalValue - totalCost);
            decimal? returnOnCost = totalCost > 0m
                ? decimal.Round(netMargin / totalCost * 100m, 2, MidpointRounding.AwayFromZero)
                : (decimal?)null;

            return new AnimalProfitabilityReport(animalId.Trim(), currencyCode.Trim().ToUpperInvariant(),
                saleValuation.FinalValue, acquisitionCost, feedCost, veterinaryCost, labourCost,
                beddingAndUtilitiesCost, transportAndMarketCost, otherRecordedCost,
                totalCost, netMargin, returnOnCost, saleValuation.QuoteId,
                saleValuation.SourceReference);
        }

        private static void ValidateCost(decimal value, string name)
        {
            if (value < 0m) throw new ArgumentOutOfRangeException(name, "Recorded costs cannot be negative.");
        }
    }
}