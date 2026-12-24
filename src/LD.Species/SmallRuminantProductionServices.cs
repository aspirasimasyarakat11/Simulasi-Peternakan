using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum GoatMilkingSession
    {
        Unspecified = 0,
        Morning = 1,
        Noon = 2,
        Evening = 3
    }

    /// <summary>Records measured milk from an individual female goat; yield is never fabricated.</summary>
    public sealed class GoatMilkRecordingService
    {
        public AnimalProductionRecord RecordMeasuredMilk(AnimalIdentity goat,
            AnimalProductionLedger ledger, SimulationTime measuredAt,
            double quantityLitres, double qualityScore, string lotId,
            string productionStageCode, string notes = null)
        {
            if (goat == null) throw new ArgumentNullException(nameof(goat));
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            if (goat.SpeciesCode != "goat" || goat.Sex != AnimalSex.Female)
                throw new InvalidOperationException("Goat milk output requires a female goat.");
            if (ledger.AnimalId != goat.Id)
                throw new InvalidOperationException("Production ledger belongs to another goat.");
            if (string.IsNullOrWhiteSpace(lotId))
                throw new ArgumentException("A traceable milk lot ID is required.", nameof(lotId));
            if (string.IsNullOrWhiteSpace(productionStageCode))
                throw new ArgumentException("A production stage code is required.", nameof(productionStageCode));
            if (double.IsNaN(quantityLitres) || double.IsInfinity(quantityLitres) || quantityLitres <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantityLitres));

            var record = new AnimalProductionRecord(goat.Id, measuredAt,
                ProductionOutputType.Milk, quantityLitres, "litre", qualityScore,
                lotId, productionStageCode, notes ?? "Measured goat milk output.");
            ledger.Append(record);
            return record;
        }

        public AnimalProductionRecord RecordMeasuredMilk(AnimalIdentity goat,
            AnimalProductionLedger ledger, SimulationTime kiddingAt, SimulationTime measuredAt,
            int lactationNumber, double quantityLitres, double qualityScore, string lotId,
            string notes = null)
        {
            if (goat == null) throw new ArgumentNullException(nameof(goat));
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            if (measuredAt < kiddingAt)
                throw new ArgumentException("Milk measurement cannot precede kidding.", nameof(measuredAt));
            if (lactationNumber < 1)
                throw new ArgumentOutOfRangeException(nameof(lactationNumber));

            return RecordMeasuredMilk(goat, ledger, measuredAt, quantityLitres,
                qualityScore, lotId, "goat_lactation_" + lactationNumber, notes);
        }

        public AnimalProductionRecord RecordMeasuredMilk(AnimalIdentity goat,
            AnimalProductionLedger ledger, SimulationTime kiddingAt, SimulationTime measuredAt,
            int lactationNumber, GoatMilkingSession session, double quantityLitres,
            double qualityScore, string lotId, string notes = null)
        {
            if (goat == null) throw new ArgumentNullException(nameof(goat));
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            if (!Enum.IsDefined(typeof(GoatMilkingSession), session))
                throw new ArgumentOutOfRangeException(nameof(session));
            if (measuredAt < kiddingAt)
                throw new ArgumentException("Milk measurement cannot precede kidding.", nameof(measuredAt));
            if (lactationNumber < 1)
                throw new ArgumentOutOfRangeException(nameof(lactationNumber));
            return RecordMeasuredMilk(goat, ledger, measuredAt, quantityLitres,
                qualityScore, lotId,
                "goat_lactation_" + lactationNumber + "_" + session.ToString().ToLowerInvariant(),
                notes ?? session.ToString().ToLowerInvariant());
        }
    }

    /// <summary>Records measured fleece from an individual sheep with shearing-lot traceability.</summary>
    public sealed class SheepWoolRecordingService
    {
        public AnimalProductionRecord RecordShearing(AnimalIdentity sheep,
            AnimalProductionLedger ledger, SimulationTime shearedAt,
            double fleeceWeightKg, double qualityScore, string lotId, string fleeceType,
            string notes = null)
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
                lotId, fleeceType, notes ?? "Measured fleece weight at shearing.");
            ledger.Append(record);
            return record;
        }
    }
}