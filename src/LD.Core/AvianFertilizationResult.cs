namespace LivestockDynasty.Core
{
    public sealed class AvianFertilizationResult
    {
        public bool Fertilized { get; }
        public AnimalId? SireId { get; }
        public string OutcomeReason { get; }

        internal AvianFertilizationResult(bool fertilized, AnimalId? sireId, string outcomeReason)
        {
            Fertilized = fertilized;
            SireId = sireId;
            OutcomeReason = outcomeReason;
        }
    }
}
