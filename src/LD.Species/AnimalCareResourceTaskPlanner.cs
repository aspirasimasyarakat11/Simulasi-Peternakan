using System;
using System.Collections.Generic;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// A non-clinical, herd-scoped work suggestion derived from an already validated
    /// resource/environment signal. It contains no individual diagnosis or treatment.
    /// </summary>
    public sealed class AnimalCareResourceTask
    {
        public string TaskCode { get; }
        public string SpeciesCode { get; }
        public string Breed { get; }
        public string AnimalClass { get; }
        public string ProductionStage { get; }
        public int AffectedAnimalCount { get; }
        public double? CleanWaterShortfallLitresPerDay { get; }
        public string ReasonCode { get; }

        internal AnimalCareResourceTask(AnimalCareResourceSignals signals, string taskCode,
            string reasonCode, double? waterShortfall)
        {
            TaskCode = taskCode;
            SpeciesCode = signals.SpeciesCode;
            Breed = signals.Breed;
            AnimalClass = signals.AnimalClass;
            ProductionStage = signals.ProductionStage;
            AffectedAnimalCount = signals.AnimalCount;
            CleanWaterShortfallLitresPerDay = waterShortfall;
            ReasonCode = reasonCode;
        }
    }

    /// <summary>
    /// Converts resource flags into actionable staff-work queue entries without
    /// assigning biological risk scores, prescribing interventions, or mutating data.
    /// Task codes are intended to match farm staff assignment task codes.
    /// </summary>
    public sealed class AnimalCareResourceTaskPlanner
    {
        public IReadOnlyList<AnimalCareResourceTask> BuildTasks(AnimalCareResourceSignals signals)
        {
            if (signals == null) throw new ArgumentNullException(nameof(signals));

            var tasks = new List<AnimalCareResourceTask>();
            if (signals.HasCleanWaterShortfall)
            {
                tasks.Add(new AnimalCareResourceTask(signals, "water_provision",
                    "clean_water_shortfall", signals.CleanWaterShortfallLitresPerDay));
            }
            if (signals.TemperatureOutsideReferenceRange)
            {
                tasks.Add(new AnimalCareResourceTask(signals, "environment_review",
                    "temperature_outside_reference", null));
            }
            if (signals.HumidityOutsideReferenceRange)
            {
                tasks.Add(new AnimalCareResourceTask(signals, "environment_review",
                    "humidity_outside_reference", null));
            }
            return tasks.AsReadOnly();
        }
    }
}