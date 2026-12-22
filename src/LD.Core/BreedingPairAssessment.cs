namespace LivestockDynasty.Core
{
    public sealed class BreedingPairAssessment
    {
        public bool IsEligible { get; }
        public string ReasonCode { get; }
        public string Explanation { get; }
        public double RelationshipCoefficient { get; }

        internal BreedingPairAssessment(bool isEligible, string reasonCode, string explanation, double relationshipCoefficient)
        {
            IsEligible = isEligible;
            ReasonCode = reasonCode;
            Explanation = explanation;
            RelationshipCoefficient = relationshipCoefficient;
        }
    }
}
