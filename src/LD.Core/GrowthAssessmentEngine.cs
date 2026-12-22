using System;

namespace LivestockDynasty.Core
{
    public sealed class GrowthAssessmentEngine
    {
        public GrowthAssessment Assess(AnimalIdentity identity, AnimalConditionSnapshot condition, GrowthCurve curve)
        {
            if (identity == null) throw new ArgumentNullException(nameof(identity));
            if (condition == null) throw new ArgumentNullException(nameof(condition));
            if (curve == null) throw new ArgumentNullException(nameof(curve));
            if (identity.Id != condition.AnimalId)
                throw new InvalidOperationException("Condition snapshot belongs to another animal.");
            if (condition.ObservedAt < identity.BirthTime)
                throw new InvalidOperationException("Condition observation predates animal birth.");
            long ageHours = condition.ObservedAt.TotalHours - identity.BirthTime.TotalHours;
            return new GrowthAssessment(curve.GetTargetWeightKg(ageHours), condition.LiveWeightKg);
        }
    }
}
