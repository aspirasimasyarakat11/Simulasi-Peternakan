using System;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Loads persisted animal-level costs and projects seller-side realized margin.</summary>
    public sealed class SqliteAnimalRealizedProfitabilityHistoryService
    {
        private readonly SqliteAnimalFeedConsumptionStore _feed;
        private readonly SqliteAnimalTreatmentStore _treatments;
        private readonly SqliteAnimalAcquisitionCostStore _acquisitionCosts;
        private readonly AnimalRealizedProfitabilityHistoryProjector _projector =
            new AnimalRealizedProfitabilityHistoryProjector();

        public SqliteAnimalRealizedProfitabilityHistoryService(SqliteDatabase database)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            _feed = new SqliteAnimalFeedConsumptionStore(database);
            _treatments = new SqliteAnimalTreatmentStore(database);
            _acquisitionCosts = new SqliteAnimalAcquisitionCostStore(database);
        }

        /// <summary>Builds a report using ownership history to determine the seller's cost window.</summary>
        public async Task<AnimalRealizedProfitabilityHistoryReport> GetReportAsync(
            PersistedAnimalSaleSettlement settlement,
            CancellationToken cancellationToken = default)
        {
            if (settlement == null) throw new ArgumentNullException(nameof(settlement));
            long ownershipStartHour = await _acquisitionCosts.GetOwnershipStartHourAsync(
                settlement, cancellationToken).ConfigureAwait(false);
            return await GetReportAsync(settlement, ownershipStartHour, cancellationToken)
                .ConfigureAwait(false);
        }

        /// <summary>
        /// Builds a report using the acquisition price linked to the animal's latest
        /// incoming ownership transfer and its exact AnimalPurchase finance entry.
        /// </summary>
        public async Task<AnimalRealizedProfitabilityHistoryReport> GetReportAsync(
            PersistedAnimalSaleSettlement settlement, long ownershipStartHour,
            CancellationToken cancellationToken = default)
        {
            if (settlement == null) throw new ArgumentNullException(nameof(settlement));
            decimal acquisitionCost = await _acquisitionCosts.GetRecordedAcquisitionCostAsync(
                settlement, ownershipStartHour, cancellationToken).ConfigureAwait(false);
            return await GetReportAsync(settlement, ownershipStartHour, acquisitionCost,
                cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Builds a report with an explicitly supplied recorded acquisition cost.</summary>
        public async Task<AnimalRealizedProfitabilityHistoryReport> GetReportAsync(
            PersistedAnimalSaleSettlement settlement, long ownershipStartHour,
            decimal recordedAcquisitionCost, CancellationToken cancellationToken = default)
        {
            if (settlement == null) throw new ArgumentNullException(nameof(settlement));
            var feed = await _feed.ReadByAnimalAndFarmAsync(settlement.AnimalId.ToString(), settlement.SellerFarmId, cancellationToken)
                .ConfigureAwait(false);
            var treatments = await _treatments.ReadByAnimalAndFarmAsync(
                settlement.AnimalId, settlement.SellerFarmId, cancellationToken).ConfigureAwait(false);
            return _projector.Build(settlement, ownershipStartHour, feed, treatments,
                recordedAcquisitionCost);
        }
    }
}