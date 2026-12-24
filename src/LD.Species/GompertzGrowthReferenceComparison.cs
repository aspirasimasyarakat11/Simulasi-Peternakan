namespace LivestockDynasty.Species
{
    /// <summary>Compares an individual duck weight observation with a sourced Gompertz population model.</summary>
    public sealed class GompertzGrowthReferenceComparison
    {
        public string SpeciesCode { get; }
        public string BreedId { get; }
        public string SexScope { get; }
        public long AnimalAgeDays { get; }
        public double ActualWeightKg { get; }
        public double ExpectedPopulationWeightKg { get; }
        public double DeviationKg { get; }
        public double DeviationPercent { get; }
        public double InflectionAgeDays { get; }
        public double InflectionWeightKg { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }
        public string PopulationScope { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }

        internal GompertzGrowthReferenceComparison(SourcedGompertzGrowthReference reference,
            long ageDays, double actualWeightKg)
        {
            SpeciesCode = reference.SpeciesCode;
            BreedId = reference.BreedId;
            SexScope = reference.SexScope;
            AnimalAgeDays = ageDays;
            ActualWeightKg = actualWeightKg;
            ExpectedPopulationWeightKg = reference.GetExpectedWeightKg(ageDays);
            DeviationKg = actualWeightKg - ExpectedPopulationWeightKg;
            DeviationPercent = DeviationKg / ExpectedPopulationWeightKg * 100.0;
            InflectionAgeDays = reference.InflectionAgeDays;
            InflectionWeightKg = reference.InflectionWeightKg;
            SourceTitle = reference.SourceTitle;
            SourceUri = reference.SourceUri;
            SourcePublisher = reference.SourcePublisher;
            PopulationScope = reference.PopulationScope;
            EvidenceGrade = reference.EvidenceGrade;
        }
    }
}
