using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Records measured milk output for an individual dairy cow. It deliberately does
    /// not predict yield: quantity must come from a milking event or player input.
    /// </summary>
    public sealed class DairyMilkRecordingService
    {
        public AnimalProductionRecord RecordMeasuredMilk(
            AnimalIdentity animal,
            AnimalProductionLedger ledger,
            SimulationTime calvingAt,
            SimulationTime measuredAt,
            int lactationNumber,
            double quantityLitres,
            double qualityScore,
            string lotId,
            string notes = null)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            if (animal.SpeciesCode != "cattle" || animal.Sex != AnimalSex.Female)
                throw new InvalidOperationException("Dairy milk output requires an individual female cattle record.");
            if (ledger.AnimalId != animal.Id)
                throw new InvalidOperationException("Production ledger belongs to another animal.");
            if (measuredAt < calvingAt)
                throw new ArgumentException("Milk measurement cannot precede calving.", nameof(measuredAt));
            if (lactationNumber < 1)
                throw new ArgumentOutOfRangeException(nameof(lactationNumber));
            if (string.IsNullOrWhiteSpace(lotId))
                throw new ArgumentException("A traceable milk lot ID is required.", nameof(lotId));
            if (double.IsNaN(quantityLitres) || double.IsInfinity(quantityLitres) || quantityLitres <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantityLitres));

            var record = new AnimalProductionRecord(animal.Id, measuredAt,
                ProductionOutputType.Milk, quantityLitres, "litre", qualityScore,
                lotId, "dairy_lactation_" + lactationNumber, notes);
            ledger.Append(record);
            return record;
        }
    }
}