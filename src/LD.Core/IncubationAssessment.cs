using System;
using System.Collections.Generic;

namespace LivestockDynasty.Core
{
    public sealed class IncubationAssessment
    {
        private readonly string[] _deviations;
        public IncubationStage Stage { get; }
        public IReadOnlyList<string> Deviations => _deviations;
        public bool IsWithinConfiguredEnvelope => _deviations.Length == 0;

        internal IncubationAssessment(IncubationStage stage, List<string> deviations)
        {
            Stage = stage;
            _deviations = deviations.ToArray();
        }
    }

    /// <summary>Compares observed incubator conditions with the selected reviewed profile.</summary>
    public static class IncubationAssessmentEngine
    {
        public static IncubationAssessment Assess(AvianIncubationProfile profile,
            IncubationEnvironmentReading reading, int incubationDay)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (reading == null) throw new ArgumentNullException(nameof(reading));
            if (incubationDay < 1) throw new ArgumentOutOfRangeException(nameof(incubationDay));

            var stage = profile.GetStage(incubationDay);
            var deviations = new List<string>();
            if (stage == IncubationStage.Completed)
            {
                deviations.Add("Incubation period has passed the configured completion day.");
                return new IncubationAssessment(stage, deviations);
            }

            var minTemp = stage == IncubationStage.Setting ? profile.SettingMinTemperatureC : profile.LockdownMinTemperatureC;
            var maxTemp = stage == IncubationStage.Setting ? profile.SettingMaxTemperatureC : profile.LockdownMaxTemperatureC;
            var minHumidity = stage == IncubationStage.Setting ? profile.SettingMinRelativeHumidity : profile.LockdownMinRelativeHumidity;
            var maxHumidity = stage == IncubationStage.Setting ? profile.SettingMaxRelativeHumidity : profile.LockdownMaxRelativeHumidity;

            if (reading.TemperatureC < minTemp || reading.TemperatureC > maxTemp)
                deviations.Add("Temperature outside configured range.");
            if (minHumidity.HasValue && maxHumidity.HasValue &&
                (reading.RelativeHumidity < minHumidity.Value || reading.RelativeHumidity > maxHumidity.Value))
                deviations.Add("Relative humidity outside configured range.");
            if (reading.VentilationIndex <= 0)
                deviations.Add("Ventilation reading indicates no air exchange.");
            if (profile.ShouldTurnEggs(incubationDay) &&
                (reading.TurnsCompletedInPrevious24Hours < profile.MinimumTurnsPerDay ||
                 reading.TurnsCompletedInPrevious24Hours > profile.MaximumTurnsPerDay))
                deviations.Add("Egg turning frequency outside configured range.");
            if (!profile.ShouldTurnEggs(incubationDay) && reading.TurnsCompletedInPrevious24Hours != 0)
                deviations.Add("Egg turning should have stopped for lockdown.");

            return new IncubationAssessment(stage, deviations);
        }
    }
}