using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Records measured milk output for an individual doe. It does not predict yield;
    /// quantity must come from a milking event or player measurement.
    /// </summary>
    public sealed class GoatMilkRecordingService
    {
        public AnimalProductionRecord RecordMeasuredMilk(
            AnimalIdentity doe,
            AnimalProductionLedger ledger,
            SimulationTime kiddingAt,
            SimulationTime measuredAt,
            int lactationNumber,
            double quantityLitres,
            double qualityScore,
            string lotId,
            string notes = null)
        {
            if (doe == null) throw new ArgumentNullException(nameof(doe));
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            if (doe.SpeciesCode != "goat" || doe.Sex != AnimalSex.Female)
                throw new InvalidOperationException("Goat milk output requires an individual female goat record.");
            if (ledger.AnimalId != doe.Id)
                throw new InvalidOperationException("Production ledger belongs to another animal.");
            if (measuredAt < kiddingAt)
                throw new ArgumentException("Milk measurement cannot precede kidding.", nameof(measuredAt));
            if (lactationNumber < 1)
                throw new ArgumentOutOfRangeException(nameof(lactationNumber));
            if (string.IsNullOrWhiteSpace(lotId))
                throw new ArgumentException("A traceable milk lot ID is required.", nameof(lotId));
            if (double.IsNaN(quantityLitres) || double.IsInfinity(quantityLitres) || quantityLitres <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantityLitres));
            if (double.IsNaN(qualityScore) || double.IsInfinity(qualityScore) ||
                qualityScore < 0 || qualityScore > 100)
                throw new ArgumentOutOfRangeException(nameof(qualityScore));

            var record = new AnimalProductionRecord(doe.Id, measuredAt,
                ProductionOutputType.Milk, quantityLitres, "litre", qualityScore,
                lotId, "goat_lactation_" + lactationNumber, notes);
            ledger.Append(record);
            return record;
        }
    }
}
