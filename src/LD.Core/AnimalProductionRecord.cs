using System;

namespace LivestockDynasty.Core
{
    /// <summary>Immutable production observation tied to an individual animal and traceable lot.</summary>
    public sealed class AnimalProductionRecord
    {
        public Guid RecordId { get; }
        public AnimalId AnimalId { get; }
        public SimulationTime RecordedAt { get; }
        public ProductionOutputType OutputType { get; }
        public double Quantity { get; }
        public string UnitCode { get; }
        public double QualityScore { get; }
        public string LotId { get; }
        public string ProductionStageCode { get; }
        public string Notes { get; }

        public AnimalProductionRecord(AnimalId animalId, SimulationTime recordedAt,
            ProductionOutputType outputType, double quantity, string unitCode,
            double qualityScore = 0, string lotId = null,
            string productionStageCode = null, string notes = null)
        {
            if (!Enum.IsDefined(typeof(ProductionOutputType), outputType))
                throw new ArgumentOutOfRangeException(nameof(outputType));
            if (double.IsNaN(quantity) || double.IsInfinity(quantity) || quantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be finite and greater than zero.");
            if (string.IsNullOrWhiteSpace(unitCode))
                throw new ArgumentException("Unit code is required.", nameof(unitCode));
            if (double.IsNaN(qualityScore) || double.IsInfinity(qualityScore) || qualityScore < 0 || qualityScore > 100)
                throw new ArgumentOutOfRangeException(nameof(qualityScore));

            RecordId = Guid.NewGuid();
            AnimalId = animalId;
            RecordedAt = recordedAt;
            OutputType = outputType;
            Quantity = quantity;
            UnitCode = unitCode.Trim().ToLowerInvariant();
            QualityScore = qualityScore;
            LotId = NormalizeOptional(lotId);
            ProductionStageCode = NormalizeOptional(productionStageCode);
            Notes = NormalizeOptional(notes);
        }

        private static string NormalizeOptional(string value) =>
            value == null ? null : value.Trim();
    }
}