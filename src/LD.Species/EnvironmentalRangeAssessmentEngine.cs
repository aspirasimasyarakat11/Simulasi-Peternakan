using System;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Compares measured ambient temperature and humidity to an explicitly approved,
    /// population-scoped reference. It deliberately does not infer combined heat stress.
    /// </summary>
    public sealed class EnvironmentalRangeAssessmentEngine
    {
        public EnvironmentalRangeAssessment Assess(string speciesCode, string breed,
            string animalClass, string productionStage, double observedTemperatureCelsius,
            double observedRelativeHumidityPercent, EnvironmentalRangeProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            Require(speciesCode, nameof(speciesCode));
            Require(breed, nameof(breed));
            Require(animalClass, nameof(animalClass));
            Require(productionStage, nameof(productionStage));
            RequireFinite(observedTemperatureCelsius, nameof(observedTemperatureCelsius));
            RequireFinite(observedRelativeHumidityPercent, nameof(observedRelativeHumidityPercent));
            if (observedRelativeHumidityPercent < 0 || observedRelativeHumidityPercent > 100)
                throw new ArgumentOutOfRangeException(nameof(observedRelativeHumidityPercent));
            if (!profile.IsApprovedForGameplay)
                throw new InvalidOperationException("Environmental reference profile is not approved for gameplay.");
            if (!string.Equals(profile.SpeciesCode, speciesCode.Trim(), StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(profile.BreedScope, breed.Trim(), StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(profile.AnimalClass, animalClass.Trim(), StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(profile.ProductionStage, productionStage.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Environmental profile does not match species, breed, class, and stage.", nameof(profile));

            bool temperatureWithin = observedTemperatureCelsius >= profile.MinimumTemperatureCelsius &&
                observedTemperatureCelsius <= profile.MaximumTemperatureCelsius;
            bool humidityWithin = observedRelativeHumidityPercent >= profile.MinimumRelativeHumidityPercent &&
                observedRelativeHumidityPercent <= profile.MaximumRelativeHumidityPercent;

            return new EnvironmentalRangeAssessment(profile.SpeciesCode, profile.BreedScope,
                profile.AnimalClass, profile.ProductionStage, observedTemperatureCelsius,
                observedRelativeHumidityPercent, temperatureWithin, humidityWithin);
        }

        private static void Require(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Assessment scope is required.", name);
        }

        private static void RequireFinite(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentOutOfRangeException(name);
        }
    }
}
