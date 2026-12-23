namespace LivestockDynasty.Persistence
{
    /// <summary>Exact age, health and pedigree thresholds used to approve a gestation.</summary>
    public sealed class MammalianBreedingPolicySnapshot
    {
        public long MinimumFemaleAgeHours { get; }
        public long MinimumMaleAgeHours { get; }
        public long MaximumFemaleAgeHours { get; }
        public long MaximumMaleAgeHours { get; }
        public double MinimumHealthScore { get; }
        public double MaximumRelationshipCoefficient { get; }

        public MammalianBreedingPolicySnapshot(long minimumFemaleAgeHours,
            long minimumMaleAgeHours, long maximumFemaleAgeHours, long maximumMaleAgeHours,
            double minimumHealthScore, double maximumRelationshipCoefficient)
        {
            MinimumFemaleAgeHours = minimumFemaleAgeHours;
            MinimumMaleAgeHours = minimumMaleAgeHours;
            MaximumFemaleAgeHours = maximumFemaleAgeHours;
            MaximumMaleAgeHours = maximumMaleAgeHours;
            MinimumHealthScore = minimumHealthScore;
            MaximumRelationshipCoefficient = maximumRelationshipCoefficient;
        }
    }
}
