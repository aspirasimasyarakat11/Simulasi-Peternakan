using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>A measured weight point with explicit provenance; no unmeasured condition fields are synthesized.</summary>
    public sealed class AnimalWeightHistoryEntry
    {
        public AnimalId AnimalId { get; }
        public string FarmId { get; }
        public SimulationTime ObservedAt { get; }
        public double WeightKg { get; }
        public string SourceCode { get; }
        public string SourceRecordId { get; }

        public AnimalWeightHistoryEntry(AnimalId animalId, string farmId, SimulationTime observedAt,
            double weightKg, string sourceCode, string sourceRecordId)
        {
            if (animalId == default) throw new System.ArgumentException("Animal ID is required.", nameof(animalId));
            if (string.IsNullOrWhiteSpace(farmId)) throw new System.ArgumentException("Farm ID is required.", nameof(farmId));
            if (double.IsNaN(weightKg) || double.IsInfinity(weightKg) || weightKg <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(weightKg));
            if (string.IsNullOrWhiteSpace(sourceCode)) throw new System.ArgumentException("Source code is required.", nameof(sourceCode));
            if (string.IsNullOrWhiteSpace(sourceRecordId)) throw new System.ArgumentException("Source record ID is required.", nameof(sourceRecordId));
            AnimalId = animalId;
            FarmId = farmId.Trim();
            ObservedAt = observedAt;
            WeightKg = weightKg;
            SourceCode = sourceCode.Trim();
            SourceRecordId = sourceRecordId.Trim();
        }
    }
}