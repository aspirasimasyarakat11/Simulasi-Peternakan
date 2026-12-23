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
            if (!identity.BirthTimeKnown)
                throw new InvalidOperationException("Growth assessment requires a verified animal birth time.");
            if (!identity.TryGetAgeHours(condition.ObservedAt, out long ageHours))
                throw new InvalidOperationException("Condition observation predates animal birth or animal age is unknown.");
            return new GrowthAssessment(curve.GetTargetWeightKg(ageHours), condition.LiveWeightKg);
        }
    }
}