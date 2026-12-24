using System;
using System.Collections.Generic;
using System.Linq;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Auditable seller-side profitability using only feed and veterinary events
    /// recorded against this animal while it belonged to the selling farm.
    /// Shared payroll, utilities, housing and other overhead are intentionally excluded.
    /// </summary>
    public sealed class AnimalRealizedProfitabilityHistoryReport
    {
        public string AnimalId { get; }
        public string FarmId { get; }
        public long OwnershipStartHour { get; }
        public long SaleHour { get; }
        public decimal RealizedSaleProceeds { get; }
        public decimal AcquisitionCost { get; }
        public decimal FeedCost { get; }
        public decimal VeterinaryCost { get; }
        public decimal TotalDirectRecordedCost { get; }
        public decimal NetRealizedMarginBeforeSharedCosts { get; }
        public decimal? ReturnOnDirectRecordedCostPercent { get; }
        public int FeedingEventCount { get; }
        public int VeterinaryEventCount { get; }
        public string CurrencyCode { get; }

        internal AnimalRealizedProfitabilityHistoryReport(string animalId, string farmId,
            long startHour, long saleHour, decimal proceeds, decimal acquisitionCost,
            decimal feedCost, decimal veterinaryCost, decimal totalCost, decimal margin,
            decimal? returnOnCost, int feedCount, int veterinaryCount, string currency)
        {
            AnimalId = animalId; FarmId = farmId;
            OwnershipStartHour = startHour; SaleHour = saleHour;
            RealizedSaleProceeds = proceeds; AcquisitionCost = acquisitionCost;
            FeedCost = feedCost; VeterinaryCost = veterinaryCost;
            TotalDirectRecordedCost = totalCost;
            NetRealizedMarginBeforeSharedCosts = margin;
            ReturnOnDirectRecordedCostPercent = returnOnCost;
            FeedingEventCount = feedCount; VeterinaryEventCount = veterinaryCount;
            CurrencyCode = currency;
        }
    }

    public sealed class AnimalRealizedProfitabilityHistoryProjector
    {
        public AnimalRealizedProfitabilityHistoryReport Build(
            PersistedAnimalSaleSettlement settlement, long ownershipStartHour,
            IEnumerable<AnimalFeedConsumptionSummary> feedHistory,
            IEnumerable<AnimalTreatmentRecord> treatmentHistory,
            decimal acquisitionCost)
        {
            if (settlement == null) throw new ArgumentNullException(nameof(settlement));
            if (feedHistory == null) throw new ArgumentNullException(nameof(feedHistory));
            if (treatmentHistory == null) throw new ArgumentNullException(nameof(treatmentHistory));
            if (ownershipStartHour < 0 || ownershipStartHour > settlement.SettledAt.TotalHours)
                throw new ArgumentOutOfRangeException(nameof(ownershipStartHour));
            if (settlement.SalePrice <= 0 || string.IsNullOrWhiteSpace(settlement.SellerFarmId) ||
                string.IsNullOrWhiteSpace(settlement.CurrencyCode))
                throw new InvalidOperationException("A valid completed sale settlement is required.");
            if (acquisitionCost < 0) throw new ArgumentOutOfRangeException(nameof(acquisitionCost));

            var feed = feedHistory.ToArray();
            var treatments = treatmentHistory.ToArray();
            if (feed.Any(x => x == null) || treatments.Any(x => x == null))
                throw new ArgumentException("Animal cost history cannot contain null records.");

            var inWindowFeed = feed.Where(x => x.SimulationHour >= ownershipStartHour &&
                x.SimulationHour <= settlement.SettledAt.TotalHours).ToArray();
            if (inWindowFeed.Any(x => !string.Equals(x.AnimalId, settlement.AnimalId.ToString(), StringComparison.Ordinal)))
                throw new InvalidOperationException("Feed history contains a different animal.");
            if (inWindowFeed.Any(x => !string.Equals(x.FarmId, settlement.SellerFarmId, StringComparison.Ordinal)))
                throw new InvalidOperationException("Feed cost history includes another farm during the seller's ownership window.");
            if (inWindowFeed.Any(x => !string.Equals(x.CurrencyCode, settlement.CurrencyCode, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Feed cost currency differs from the sale settlement.");
            if (inWindowFeed.Any(x => string.IsNullOrWhiteSpace(x.EventId) || x.TotalCost < 0 ||
                string.IsNullOrWhiteSpace(x.ReferenceCode)))
                throw new InvalidOperationException("Feed history contains invalid cost or reference data.");
            if (inWindowFeed.Select(x => x.EventId).Distinct(StringComparer.Ordinal).Count() != inWindowFeed.Length)
                throw new InvalidOperationException("Duplicate feeding events cannot be counted twice.");

            var inWindowTreatments = treatments.Where(x => x.OccurredAt.TotalHours >= ownershipStartHour &&
                x.OccurredAt.TotalHours <= settlement.SettledAt.TotalHours).ToArray();
            if (inWindowTreatments.Any(x => x.AnimalId != settlement.AnimalId))
                throw new InvalidOperationException("Treatment history contains a different animal.");
            if (inWindowTreatments.Any(x => !string.Equals(x.CurrencyCode, settlement.CurrencyCode, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Veterinary cost currency differs from the sale settlement.");
            if (inWindowTreatments.Select(x => x.TreatmentId).Distinct().Count() != inWindowTreatments.Length)
                throw new InvalidOperationException("Duplicate treatment events cannot be counted twice.");

            decimal feedCost = 0m;
            foreach (var item in inWindowFeed) feedCost = checked(feedCost + item.TotalCost);
            decimal veterinaryCost = 0m;
            foreach (var item in inWindowTreatments) veterinaryCost = checked(veterinaryCost + item.Cost);
            decimal totalCost = checked(acquisitionCost + feedCost + veterinaryCost);
            decimal margin = checked(settlement.SalePrice - totalCost);
            decimal? roi = totalCost > 0m
                ? decimal.Round(margin / totalCost * 100m, 2, MidpointRounding.AwayFromZero)
                : (decimal?)null;

            return new AnimalRealizedProfitabilityHistoryReport(settlement.AnimalId.ToString(),
                settlement.SellerFarmId, ownershipStartHour, settlement.SettledAt.TotalHours,
                settlement.SalePrice, acquisitionCost, feedCost, veterinaryCost, totalCost,
                margin, roi, inWindowFeed.Length, inWindowTreatments.Length,
                settlement.CurrencyCode.ToUpperInvariant());
        }
    }
}