using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum CattleBodyConditionScale
    {
        BeefOneToNine = 0,
        DairyOneToFive = 1
    }

    public enum CattleBodyConditionStatus
    {
        BelowTarget = 0,
        WithinTarget = 1,
        AboveTarget = 2
    }

    /// <summary>
    /// Descriptive assessment of a manually observed body-condition score.
    /// It is not an automated visual diagnosis or a substitute for veterinary assessment.
    /// </summary>
    public sealed class CattleBodyConditionAssessment
    {
        public AnimalId AnimalId { get; }
        public double ObservedScore { get; }
        public double ScaleMinimum { get; }
        public double ScaleMaximum { get; }
        public double TargetMinimum { get; }
        public double TargetMaximum { get; }
        public CattleBodyConditionScale Scale { get; }
        public CattleBodyConditionStatus Status { get; }
        public string PopulationScope { get; }

        internal CattleBodyConditionAssessment(AnimalId animalId, double observedScore,
            double scaleMinimum, double scaleMaximum, double targetMinimum,
            double targetMaximum, CattleBodyConditionScale scale,
            CattleBodyConditionStatus status, string populationScope)
        {
            AnimalId = animalId;
            ObservedScore = observedScore;
            ScaleMinimum = scaleMinimum;
            ScaleMaximum = scaleMaximum;
            TargetMinimum = targetMinimum;
            TargetMaximum = targetMaximum;
            Scale = scale;
            Status = status;
            PopulationScope = populationScope;
        }
    }

    public sealed class CattleBodyConditionAssessmentEngine
    {
        public CattleBodyConditionAssessment AssessBeefCow(AnimalIdentity cow,
            double observedScore, SpeciesBiologyProfile beefProfile)
        {
            EnsureFemaleCattle(cow);
            return Assess(cow, observedScore, beefProfile,
                "beef_bcs_min_score", "beef_bcs_max_score",
                "beef_bcs_target_calving_min_score", "beef_bcs_target_calving_max_score",
                CattleBodyConditionScale.BeefOneToNine, "Mature beef cows at calving");
        }

        public CattleBodyConditionAssessment AssessLactatingDairyCow(AnimalIdentity cow,
            double observedScore, SpeciesBiologyProfile dairyProfile)
        {
            EnsureFemaleCattle(cow);
            return Assess(cow, observedScore, dairyProfile,
                "dairy_bcs_min_score", "dairy_bcs_max_score",
                "dairy_bcs_lactating_target_min_score", "dairy_bcs_lactating_target_max_score",
                CattleBodyConditionScale.DairyOneToFive, "Lactating dairy cows");
        }

        private static void EnsureFemaleCattle(AnimalIdentity cow)
        {
            if (cow == null) throw new ArgumentNullException(nameof(cow));
            if (cow.SpeciesCode != "cattle" || cow.Sex != AnimalSex.Female)
                throw new InvalidOperationException("Body-condition assessment applies only to female cattle.");
        }

        private static CattleBodyConditionAssessment Assess(AnimalIdentity cow,
            double observedScore, SpeciesBiologyProfile profile,
            string minCode, string maxCode, string targetMinCode, string targetMaxCode,
            CattleBodyConditionScale scale, string scope)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (profile.SpeciesCode != "cattle" ||
                !profile.TryGetParameter(minCode, out var min) ||
                !profile.TryGetParameter(maxCode, out var max) ||
                !profile.TryGetParameter(targetMinCode, out var targetMin) ||
                !profile.TryGetParameter(targetMaxCode, out var targetMax))
                throw new InvalidOperationException("A complete sourced cattle body-condition profile is required.");

            if (min.UnitCode != "score" || max.UnitCode != "score" ||
                targetMin.UnitCode != "score" || targetMax.UnitCode != "score" ||
                min.Value >= max.Value || targetMin.Value < min.Value ||
                targetMax.Value > max.Value || targetMin.Value > targetMax.Value ||
                !HasAcceptedEvidence(min) || !HasAcceptedEvidence(max) ||
                !HasAcceptedEvidence(targetMin) || !HasAcceptedEvidence(targetMax))
                throw new InvalidOperationException("The cattle body-condition scale or target is invalid.");

            if (double.IsNaN(observedScore) || double.IsInfinity(observedScore) ||
                observedScore < min.Value || observedScore > max.Value)
                throw new ArgumentOutOfRangeException(nameof(observedScore));

            var status = observedScore < targetMin.Value
                ? CattleBodyConditionStatus.BelowTarget
                : observedScore > targetMax.Value
                    ? CattleBodyConditionStatus.AboveTarget
                    : CattleBodyConditionStatus.WithinTarget;

            return new CattleBodyConditionAssessment(cow.Id, observedScore,
                min.Value, max.Value, targetMin.Value, targetMax.Value,
                scale, status, scope);
        }

        private static bool HasAcceptedEvidence(SpeciesBiologyParameter parameter)
        {
            return parameter.EvidenceGrade == BiologicalEvidenceGrade.GovernmentOrUniversity ||
                parameter.EvidenceGrade == BiologicalEvidenceGrade.PeerReviewed;
        }
    }
}
