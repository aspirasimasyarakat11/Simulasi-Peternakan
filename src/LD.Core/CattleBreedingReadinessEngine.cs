using System;

namespace LivestockDynasty.Core
{
    public enum CattleBreedingReadinessStatus
    {
        NotApplicable = 0,
        BelowTargetWeight = 1,
        TargetWeightReached = 2
    }

    /// <summary>
    /// Beef-heifer development gate based on proportion of estimated mature weight.
    /// The target is supplied by an evidence-reviewed profile, not a universal age rule.
    /// </summary>
    public sealed class CattleBreedingReadinessAssessment
    {
        public AnimalId AnimalId { get; }
        public CattleBreedingReadinessStatus Status { get; }
        public double CurrentWeightKg { get; }
        public double EstimatedMatureWeightKg { get; }
        public double MatureWeightPercent { get; }
        public double MinimumTargetPercent { get; }
        public double TargetWeightKg { get; }
        public bool IsReady => Status == CattleBreedingReadinessStatus.TargetWeightReached;

        internal CattleBreedingReadinessAssessment(AnimalId animalId,
            CattleBreedingReadinessStatus status, double currentWeightKg,
            double matureWeightKg, double matureWeightPercent, double minimumTargetPercent)
        {
            AnimalId = animalId;
            Status = status;
            CurrentWeightKg = currentWeightKg;
            EstimatedMatureWeightKg = matureWeightKg;
            MatureWeightPercent = matureWeightPercent;
            MinimumTargetPercent = minimumTargetPercent;
            TargetWeightKg = matureWeightKg * minimumTargetPercent / 100d;
        }
    }

    public sealed class CattleBreedingReadinessEngine
    {
        public CattleBreedingReadinessAssessment AssessBeefHeifer(
            AnimalIdentity animal, AnimalConditionSnapshot condition,
            double estimatedMatureWeightKg, double minimumTargetPercent = 60d)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (condition == null) throw new ArgumentNullException(nameof(condition));
            if (animal.SpeciesCode != "cattle" || animal.Sex != AnimalSex.Female)
                throw new InvalidOperationException("Beef-heifer readiness applies only to female cattle.");
            if (condition.AnimalId != animal.Id)
                throw new ArgumentException("Condition snapshot belongs to another animal.", nameof(condition));
            if (double.IsNaN(estimatedMatureWeightKg) || double.IsInfinity(estimatedMatureWeightKg) || estimatedMatureWeightKg <= 0)
                throw new ArgumentOutOfRangeException(nameof(estimatedMatureWeightKg));
            if (double.IsNaN(minimumTargetPercent) || double.IsInfinity(minimumTargetPercent) ||
                minimumTargetPercent <= 0 || minimumTargetPercent > 100)
                throw new ArgumentOutOfRangeException(nameof(minimumTargetPercent));

            var percent = condition.LiveWeightKg / estimatedMatureWeightKg * 100d;
            var status = percent >= minimumTargetPercent
                ? CattleBreedingReadinessStatus.TargetWeightReached
                : CattleBreedingReadinessStatus.BelowTargetWeight;

            return new CattleBreedingReadinessAssessment(animal.Id, status,
                condition.LiveWeightKg, estimatedMatureWeightKg, percent, minimumTargetPercent);
        }
    }
}