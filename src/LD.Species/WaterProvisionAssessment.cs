namespace LivestockDynasty.Species
{
    /// <summary>Read-only daily drinking-water availability assessment; it never consumes stock.</summary>
    public sealed class WaterProvisionAssessment
    {
        public string SpeciesCode { get; }
        public string Breed { get; }
        public string AnimalClass { get; }
        public string ProductionStage { get; }
        public int AnimalCount { get; }
        public double RequiredLitresPerDay { get; }
        public double AvailableCleanLitresPerDay { get; }
        public double ShortfallLitresPerDay { get; }
        public double SurplusLitresPerDay { get; }
        public double RequiredLitresPerHeadPerDay { get; }
        public bool HasSufficientCleanWater => ShortfallLitresPerDay <= 0.000001;

        internal WaterProvisionAssessment(string speciesCode, string breed,
            string animalClass, string productionStage, int animalCount,
            double required, double available, double perHead)
        {
            SpeciesCode = speciesCode;
            Breed = breed;
            AnimalClass = animalClass;
            ProductionStage = productionStage;
            AnimalCount = animalCount;
            RequiredLitresPerDay = required;
            AvailableCleanLitresPerDay = available;
            ShortfallLitresPerDay = required > available ? required - available : 0;
            SurplusLitresPerDay = available > required ? available - required : 0;
            RequiredLitresPerHeadPerDay = perHead;
        }
    }
}