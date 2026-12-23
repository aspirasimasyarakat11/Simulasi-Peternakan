using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>Records measured milk from an individual female goat; yield is never fabricated.</summary>
    public sealed class GoatMilkRecordingService
    {
        public AnimalProductionRecord RecordMeasuredMilk(AnimalIdentity goat,
            AnimalProductionLedger ledger, SimulationTime measuredAt,
            double quantityLitres, double qualityScore, string lotId, string productionStageCode)
        {
            if (goat == null) throw new ArgumentNullException(nameof(goat));
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            if (goat.SpeciesCode != "goat" || goat.Sex != AnimalSex.Female)
                throw new InvalidOperationException("Goat milk output requires a female goat.");
            if (ledger.AnimalId != goat.Id)
                throw new InvalidOperationException("Production ledger belongs to another goat.");
            if (string.IsNullOrWhiteSpace(lotId))
                throw new ArgumentException("A traceable milk lot ID is required.", nameof(lotId));
            if (double.IsNaN(quantityLitres) || double.IsInfinity(quantityLitres) || quantityLitres <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantityLitres));

            var record = new AnimalProductionRecord(goat.Id, measuredAt,
                ProductionOutputType.Milk, quantityLitres, "litre", qualityScore,
                lotId, productionStageCode, "Measured goat milk output.");
            ledger.Append(record);
            return record;
        }

        public AnimalProductionRecord RecordMeasuredMilk(AnimalIdentity goat,
            AnimalProductionLedger ledger, SimulationTime kiddingAt, SimulationTime measuredAt,
            int lactationNumber, double quantityLitres, double qualityScore, string lotId,
            string notes = null)
        {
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
            if (goat == null) throw new ArgumentNullException(nameof(goat));
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            if (goat.SpeciesCode != "goat" || goat.Sex != AnimalSex.Female)
                throw new InvalidOperationException("Goat milk output requires an individual female goat.");
            if (ledger.AnimalId != goat.Id)
                throw new InvalidOperationException("Production ledger belongs to another goat.");

            var stageCode = "goat_lactation_" + lactationNumber;
            var record = new AnimalProductionRecord(goat.Id, measuredAt,
                ProductionOutputType.Milk, quantityLitres, "litre", qualityScore,
                lotId, stageCode, notes ?? "Measured goat milk output.");
            ledger.Append(record);
            return record;
        }
    }

    /// <summary>Records measured fleece from an individual sheep with shearing-lot traceability.</summary>
    public sealed class SheepWoolRecordingService
    {
        public AnimalProductionRecord RecordShearing(AnimalIdentity sheep,
            AnimalProductionLedger ledger, SimulationTime shearedAt,
            double fleeceWeightKg, double qualityScore, string lotId, string fleeceType)
        {
            if (sheep == null) throw new ArgumentNullException(nameof(sheep));
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            if (sheep.SpeciesCode != "sheep")
                throw new InvalidOperationException("Wool output requires an individual sheep.");
            if (ledger.AnimalId != sheep.Id)
                throw new InvalidOperationException("Production ledger belongs to another sheep.");
            if (string.IsNullOrWhiteSpace(lotId))
                throw new ArgumentException("A traceable fleece lot ID is required.", nameof(lotId));
            if (double.IsNaN(fleeceWeightKg) || double.IsInfinity(fleeceWeightKg) || fleeceWeightKg <= 0)
                throw new ArgumentOutOfRangeException(nameof(fleeceWeightKg));

            var record = new AnimalProductionRecord(sheep.Id, shearedAt,
                ProductionOutputType.Wool, fleeceWeightKg, "kg", qualityScore,
                lotId, fleeceType, "Measured fleece weight at shearing.");
            ledger.Append(record);
            return record;
        }
    }
}