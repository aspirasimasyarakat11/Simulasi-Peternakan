using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public sealed class AnimalMeatProcessingResult
    {
        public AnimalProductionRecord ProductionRecord { get; }
        public double LiveWeightKg { get; }
        public double CarcassWeightKg { get; }
        public double DressingPercentage { get; }

        internal AnimalMeatProcessingResult(AnimalProductionRecord record,
            double liveWeightKg, double carcassWeightKg)
        {
            ProductionRecord = record;
            LiveWeightKg = liveWeightKg;
            CarcassWeightKg = carcassWeightKg;
            DressingPercentage = carcassWeightKg / liveWeightKg * 100d;
        }
    }

    /// <summary>
    /// Records measured carcass output for meat livestock and closes the individual lifecycle.
    /// It does not invent dressing percentages or slaughter weights.
    /// </summary>
    public sealed class AnimalMeatProcessingService
    {
        public AnimalMeatProcessingResult Process(AnimalIdentity animal,
            AnimalLifecycle lifecycle, AnimalProductionLedger ledger,
            SimulationTime processedAt, double liveWeightKg, double carcassWeightKg,
            double qualityScore, string lotId)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (lifecycle == null) throw new ArgumentNullException(nameof(lifecycle));
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            if (lifecycle.Status != AnimalLifecycleStatus.Alive)
                throw new InvalidOperationException("Only a living animal can be processed.");
            if (animal.SpeciesCode == "horse")
                throw new InvalidOperationException("Horse racing animals are excluded from the standard meat-processing workflow.");
            if (animal.SpeciesCode != "cattle" && animal.SpeciesCode != "chicken" &&
                animal.SpeciesCode != "goat" && animal.SpeciesCode != "sheep" &&
                animal.SpeciesCode != "pig" && animal.SpeciesCode != "duck")
                throw new InvalidOperationException("Species is not enabled for meat processing.");
            if (ledger.AnimalId != animal.Id)
                throw new InvalidOperationException("Production ledger belongs to another animal.");
            if (processedAt < animal.BirthTime)
                throw new ArgumentException("Processing time cannot precede animal birth.", nameof(processedAt));
            if (string.IsNullOrWhiteSpace(lotId))
                throw new ArgumentException("A traceable carcass lot ID is required.", nameof(lotId));
            ValidatePositive(liveWeightKg, nameof(liveWeightKg));
            ValidatePositive(carcassWeightKg, nameof(carcassWeightKg));
            if (carcassWeightKg > liveWeightKg)
                throw new ArgumentOutOfRangeException(nameof(carcassWeightKg),
                    "Carcass weight cannot exceed measured live weight.");

            var record = new AnimalProductionRecord(animal.Id, processedAt,
                ProductionOutputType.Meat, carcassWeightKg, "kg", qualityScore,
                lotId, "carcass", "Measured live weight " + liveWeightKg.ToString("0.###") +
                " kg; dressing percentage " + (carcassWeightKg / liveWeightKg * 100d).ToString("0.##") + "%.");
            ledger.Append(record);
            lifecycle.MarkDeceased();
            return new AnimalMeatProcessingResult(record, liveWeightKg, carcassWeightKg);
        }

        private static void ValidatePositive(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}