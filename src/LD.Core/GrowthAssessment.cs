namespace LivestockDynasty.Core
{
    public sealed class GrowthAssessment
    {
        public double TargetWeightKg { get; }
        public double ActualWeightKg { get; }
        public double DeviationPercent { get; }

        internal GrowthAssessment(double targetWeightKg, double actualWeightKg)
        {
            TargetWeightKg = targetWeightKg;
            ActualWeightKg = actualWeightKg;
            DeviationPercent = (actualWeightKg - targetWeightKg) / targetWeightKg * 100.0;
        }
    }
}
