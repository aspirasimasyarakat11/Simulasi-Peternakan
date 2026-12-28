namespace LivestockDynasty.Species
{
    /// <summary>
    /// Describes whether a measured ambient reading is inside a reviewed reference band.
    /// This is not a diagnosis, heat-stress index, or treatment recommendation.
    /// </summary>
    public sealed class EnvironmentalRangeAssessment
    {
        public string SpeciesCode { get; }
        public string Breed { get; }
        public string AnimalClass { get; }
        public string ProductionStage { get; }
        public double ObservedTemperatureCelsius { get; }
        public double ObservedRelativeHumidityPercent { get; }
        public bool TemperatureWithinReferenceRange { get; }
        public bool RelativeHumidityWithinReferenceRange { get; }
        public bool BothWithinReferenceRanges =>
            TemperatureWithinReferenceRange && RelativeHumidityWithinReferenceRange;

        internal EnvironmentalRangeAssessment(string speciesCode, string breed,
            string animalClass, string productionStage, double temperatureCelsius,
            double relativeHumidityPercent, bool temperatureWithin, bool humidityWithin)
        {
            SpeciesCode = speciesCode;
            Breed = breed;
            AnimalClass = animalClass;
            ProductionStage = productionStage;
            ObservedTemperatureCelsius = temperatureCelsius;
            ObservedRelativeHumidityPercent = relativeHumidityPercent;
            TemperatureWithinReferenceRange = temperatureWithin;
            RelativeHumidityWithinReferenceRange = humidityWithin;
        }
    }
}
