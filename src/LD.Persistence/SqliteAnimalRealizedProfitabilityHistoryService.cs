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
        private readonly AnimalRealizedProfitabilityHistoryProjector _projector =
            new AnimalRealizedProfitabilityHistoryProjector();

        public SqliteAnimalRealizedProfitabilityHistoryService(SqliteDatabase database)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            _feed = new SqliteAnimalFeedConsumptionStore(database);
            _treatments = new SqliteAnimalTreatmentStore(database);
        }

        public async Task<AnimalRealizedProfitabilityHistoryReport> GetReportAsync(
            PersistedAnimalSaleSettlement settlement, long ownershipStartHour,
            decimal recordedAcquisitionCost, CancellationToken cancellationToken = default)
        {
            if (settlement == null) throw new ArgumentNullException(nameof(settlement));
            var feed = await _feed.ReadByAnimalAsync(settlement.AnimalId.ToString(), cancellationToken)
                .ConfigureAwait(false);
            var treatments = await _treatments.ReadByAnimalAndFarmAsync(
                settlement.AnimalId, settlement.SellerFarmId, cancellationToken).ConfigureAwait(false);
            return _projector.Build(settlement, ownershipStartHour, feed, treatments,
                recordedAcquisitionCost);
        }
    }
}