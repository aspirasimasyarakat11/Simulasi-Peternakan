namespace LivestockDynasty.Species
{
    /// <summary>
    /// Read-only operational signals derived from independently reviewed water and
    /// environmental assessments. These signals are not a clinical diagnosis or welfare score.
    /// </summary>
    public sealed class AnimalCareResourceSignals
    {
        public string SpeciesCode { get; }
        public string Breed { get; }
        public string AnimalClass { get; }
        public string ProductionStage { get; }
        public int AnimalCount { get; }
        public bool HasCleanWaterShortfall { get; }
        public double CleanWaterShortfallLitresPerDay { get; }
        public bool TemperatureOutsideReferenceRange { get; }
        public bool HumidityOutsideReferenceRange { get; }
        public bool HasAnyRecordedResourceOrEnvironmentSignal =>
            HasCleanWaterShortfall || TemperatureOutsideReferenceRange ||
            HumidityOutsideReferenceRange;

        internal AnimalCareResourceSignals(WaterProvisionAssessment water,
            EnvironmentalRangeAssessment environment)
        {
            SpeciesCode = water.SpeciesCode;
            Breed = water.Breed;
            AnimalClass = water.AnimalClass;
            ProductionStage = water.ProductionStage;
            AnimalCount = water.AnimalCount;
            HasCleanWaterShortfall = !water.HasSufficientCleanWater;
            CleanWaterShortfallLitresPerDay = water.ShortfallLitresPerDay;
            TemperatureOutsideReferenceRange = !environment.TemperatureWithinReferenceRange;
            HumidityOutsideReferenceRange = !environment.RelativeHumidityWithinReferenceRange;
        }
    }
}
