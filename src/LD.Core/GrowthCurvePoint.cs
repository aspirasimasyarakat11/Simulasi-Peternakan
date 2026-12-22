using System;

namespace LivestockDynasty.Core
{
    public sealed class GrowthCurvePoint
    {
        public long AgeHours { get; }
        public double TargetWeightKg { get; }

        public GrowthCurvePoint(long ageHours, double targetWeightKg)
        {
            if (ageHours < 0) throw new ArgumentOutOfRangeException(nameof(ageHours));
            if (double.IsNaN(targetWeightKg) || double.IsInfinity(targetWeightKg) || targetWeightKg <= 0)
                throw new ArgumentOutOfRangeException(nameof(targetWeightKg));
            AgeHours = ageHours;
            TargetWeightKg = targetWeightKg;
        }
    }
}
