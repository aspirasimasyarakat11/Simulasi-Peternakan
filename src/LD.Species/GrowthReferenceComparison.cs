namespace LivestockDynasty.Species
{
    /// <summary>Descriptive comparison to a sourced population age-band benchmark.</summary>
    public sealed class GrowthReferenceComparison
    {
        public string SpeciesCode { get; }
        public string BreedId { get; }
        public string SexScope { get; }
        public long AnimalAgeDays { get; }
        public long BenchmarkMinimumAgeDays { get; }
        public long BenchmarkMaximumAgeDays { get; }
        public double ActualWeightKg { get; }
        public double MeanWeightKg { get; }
        public double? StandardDeviationKg { get; }
        public double DeviationKg { get; }
        public double DeviationPercent { get; }
        public double? ZScore { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }
        public string PopulationScope { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }

        internal GrowthReferenceComparison(AgeBandGrowthReference reference,
            AgeBandGrowthPoint benchmark, long ageDays, double actualWeightKg)
        {
            SpeciesCode = reference.SpeciesCode;
            BreedId = reference.BreedId;
            SexScope = reference.SexScope;
            AnimalAgeDays = ageDays;
            BenchmarkMinimumAgeDays = benchmark.MinimumAgeDays;
            BenchmarkMaximumAgeDays = benchmark.MaximumAgeDays;
            ActualWeightKg = actualWeightKg;
            MeanWeightKg = benchmark.MeanWeightKg;
            StandardDeviationKg = benchmark.StandardDeviationKg;
            DeviationKg = actualWeightKg - benchmark.MeanWeightKg;
            DeviationPercent = DeviationKg / benchmark.MeanWeightKg * 100.0;
            ZScore = benchmark.StandardDeviationKg.HasValue && benchmark.StandardDeviationKg.Value > 0
                ? (double?)(DeviationKg / benchmark.StandardDeviationKg.Value) : null;
            SourceTitle = reference.SourceTitle;
            SourceUri = reference.SourceUri;
            SourcePublisher = reference.SourcePublisher;
            PopulationScope = reference.PopulationScope;
            EvidenceGrade = reference.EvidenceGrade;
        }
    }
}
