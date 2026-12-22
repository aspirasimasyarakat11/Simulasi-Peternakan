using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Immutable database projection for an individual animal production record.</summary>
    public sealed class PersistedAnimalProductionRecord
    {
        public Guid RecordId { get; }
        public string FarmId { get; }
        public AnimalId AnimalId { get; }
        public SimulationTime RecordedAt { get; }
        public ProductionOutputType OutputType { get; }
        public double Quantity { get; }
        public string UnitCode { get; }
        public double QualityScore { get; }
        public string LotId { get; }
        public string ProductionStageCode { get; }
        public string Notes { get; }

        public PersistedAnimalProductionRecord(Guid recordId, string farmId, AnimalId animalId,
            SimulationTime recordedAt, ProductionOutputType outputType, double quantity,
            string unitCode, double qualityScore, string lotId, string productionStageCode, string notes)
        {
            RecordId = recordId;
            FarmId = farmId;
            AnimalId = animalId;
            RecordedAt = recordedAt;
            OutputType = outputType;
            Quantity = quantity;
            UnitCode = unitCode;
            QualityScore = qualityScore;
            LotId = lotId;
            ProductionStageCode = productionStageCode;
            Notes = notes;
        }
    }
}
