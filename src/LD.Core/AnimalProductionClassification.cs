using System;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Explicit, time-scoped husbandry classification used to select species requirement profiles.
    /// This record never infers class or production stage from age, sex, or breed.
    /// </summary>
    public sealed class AnimalProductionClassification
    {
        public AnimalId AnimalId { get; }
        public string AnimalClass { get; }
        public string ProductionStage { get; }
        public long EffectiveSimulationHour { get; }
        public string SourceReference { get; }
        public string RecordedBy { get; }

        public AnimalProductionClassification(AnimalId animalId, string animalClass,
            string productionStage, long effectiveSimulationHour, string sourceReference,
            string recordedBy)
        {
            Require(animalClass, nameof(animalClass));
            Require(productionStage, nameof(productionStage));
            Require(sourceReference, nameof(sourceReference));
            Require(recordedBy, nameof(recordedBy));
            if (effectiveSimulationHour < 0)
                throw new ArgumentOutOfRangeException(nameof(effectiveSimulationHour));

            AnimalId = animalId;
            AnimalClass = animalClass.Trim();
            ProductionStage = productionStage.Trim();
            EffectiveSimulationHour = effectiveSimulationHour;
            SourceReference = sourceReference.Trim();
            RecordedBy = recordedBy.Trim();
        }

        private static void Require(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Explicit classification and provenance are required.", name);
        }
    }
}
