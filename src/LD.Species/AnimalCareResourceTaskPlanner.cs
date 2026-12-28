using System;
using System.Collections.Generic;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Converts already-reviewed resource/environment signals into actionable, group-scoped
    /// work items. It does not assign staff, rank biological risk, diagnose disease, or prescribe
    /// environmental treatment; human review remains required before execution.
    /// </summary>
    public sealed class AnimalCareResourceTaskPlanner
    {
        public IReadOnlyList<AnimalCareResourceTask> CreateTasks(
            AnimalCareResourceSignals signals, string sourceAssessmentReference)
        {
            if (signals == null) throw new ArgumentNullException(nameof(signals));
            if (string.IsNullOrWhiteSpace(sourceAssessmentReference))
                throw new ArgumentException("A source assessment reference is required.",
                    nameof(sourceAssessmentReference));

            var tasks = new List<AnimalCareResourceTask>();
            if (signals.HasCleanWaterShortfall)
            {
                tasks.Add(Create(signals, "replenish_clean_water",
                    "Provide the recorded clean-water shortfall and verify drinker availability.",
                    signals.CleanWaterShortfallLitresPerDay, sourceAssessmentReference));
            }

            if (signals.TemperatureOutsideReferenceRange)
            {
                tasks.Add(Create(signals, "inspect_temperature_reading",
                    "Recheck the temperature sensor and inspect the housing environment; obtain qualified review before intervention.",
                    0, sourceAssessmentReference));
            }

            if (signals.HumidityOutsideReferenceRange)
            {
                tasks.Add(Create(signals, "inspect_humidity_reading",
                    "Recheck the humidity sensor and inspect the housing environment; obtain qualified review before intervention.",
                    0, sourceAssessmentReference));
            }

            return tasks.AsReadOnly();
        }

        private static AnimalCareResourceTask Create(AnimalCareResourceSignals signals,
            string actionCode, string instruction, double quantity, string source)
        {
            return new AnimalCareResourceTask(signals.SpeciesCode, signals.Breed,
                signals.AnimalClass, signals.ProductionStage, signals.AnimalCount,
                actionCode, instruction, quantity, source.Trim());
        }
    }

    /// <summary>
    /// A review-required task for one matched species/breed/class/stage population.
    /// Water quantity is the assessed shortfall in litres per day; environmental tasks
    /// intentionally carry no invented intervention quantity.
    /// </summary>
    public sealed class AnimalCareResourceTask
    {
        public string SpeciesCode { get; }
        public string Breed { get; }
        public string AnimalClass { get; }
        public string ProductionStage { get; }
        public int AnimalCount { get; }
        public string ActionCode { get; }
        public string Instruction { get; }
        public double QuantityLitresPerDay { get; }
        public string SourceAssessmentReference { get; }
        public bool RequiresHumanReview => true;

        internal AnimalCareResourceTask(string speciesCode, string breed, string animalClass,
            string productionStage, int animalCount, string actionCode, string instruction,
            double quantityLitresPerDay, string sourceAssessmentReference)
        {
            SpeciesCode = speciesCode;
            Breed = breed;
            AnimalClass = animalClass;
            ProductionStage = productionStage;
            AnimalCount = animalCount;
            ActionCode = actionCode;
            Instruction = instruction;
            QuantityLitresPerDay = quantityLitresPerDay;
            SourceAssessmentReference = sourceAssessmentReference;
        }
    }
}
