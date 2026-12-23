using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum SowBodyConditionStage
    {
        AtBreeding = 0,
        MidGestation = 1,
        PreFarrowing = 2
    }

    public enum SowBodyConditionStatus
    {
        BelowTarget = 0,
        WithinTarget = 1,
        AboveTarget = 2
    }

    /// <summary>
    /// Manual sow body-condition assessment against production-stage references.
    /// This subjective score is not a substitute for measured backfat.
    /// </summary>
    public sealed class SowBodyConditionAssessment
    {
        public AnimalId SowId { get; }
        public SowBodyConditionStage Stage { get; }
        public double ObservedScore { get; }
        public double ScaleMinimum { get; }
        public double ScaleMaximum { get; }
        public double TargetMinimum { get; }
        public double TargetMaximum { get; }
        public SowBodyConditionStatus Status { get; }
        public string PopulationScope { get; }

        internal SowBodyConditionAssessment(AnimalId sowId, SowBodyConditionStage stage,
            double observedScore, double scaleMinimum, double scaleMaximum,
            double targetMinimum, double targetMaximum, SowBodyConditionStatus status,
            string populationScope)
        {
            SowId = sowId;
            Stage = stage;
            ObservedScore = observedScore;
            ScaleMinimum = scaleMinimum;
            ScaleMaximum = scaleMaximum;
            TargetMinimum = targetMinimum;
            TargetMaximum = targetMaximum;
            Status = status;
            PopulationScope = populationScope;
        }
    }

    public sealed class SowBodyConditionAssessmentEngine
    {
        public SowBodyConditionAssessment Assess(AnimalIdentity sow, double observedScore,
            SowBodyConditionStage stage, SpeciesBiologyProfile pigProfile)
        {
            if (sow == null) throw new ArgumentNullException(nameof(sow));
            if (pigProfile == null) throw new ArgumentNullException(nameof(pigProfile));
            if (sow.SpeciesCode != "pig" || sow.Sex != AnimalSex.Female)
                throw new InvalidOperationException("Sow body-condition assessment requires a female pig.");
            if (pigProfile.SpeciesCode != "pig")
                throw new InvalidOperationException("A pig biology profile is required.");

            string minimumCode;
            string maximumCode;
            string scope;
            switch (stage)
            {
                case SowBodyConditionStage.AtBreeding:
                    minimumCode = "sow_bcs_breeding_min_score";
                    maximumCode = "sow_bcs_breeding_max_score";
                    scope = "Sows at breeding";
                    break;
                case SowBodyConditionStage.MidGestation:
                    minimumCode = "sow_bcs_mid_gestation_min_score";
                    maximumCode = "sow_bcs_mid_gestation_max_score";
                    scope = "Sows at mid-gestation";
                    break;
                case SowBodyConditionStage.PreFarrowing:
                    minimumCode = "sow_bcs_pre_farrowing_min_score";
                    maximumCode = "sow_bcs_pre_farrowing_max_score";
                    scope = "Sows approximately 14 days before farrowing";
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(stage));
            }

            if (!pigProfile.TryGetParameter("sow_bcs_min_score", out var scaleMin) ||
                !pigProfile.TryGetParameter("sow_bcs_max_score", out var scaleMax) ||
                !pigProfile.TryGetParameter(minimumCode, out var targetMin) ||
                !pigProfile.TryGetParameter(maximumCode, out var targetMax))
                throw new InvalidOperationException("A complete sourced sow BCS profile is required.");

            if (scaleMin.UnitCode != "score" || scaleMax.UnitCode != "score" ||
                targetMin.UnitCode != "score" || targetMax.UnitCode != "score" ||
                scaleMin.Value >= scaleMax.Value || targetMin.Value < scaleMin.Value ||
                targetMax.Value > scaleMax.Value || targetMin.Value > targetMax.Value ||
                !HasAcceptedEvidence(scaleMin) || !HasAcceptedEvidence(scaleMax) ||
                !HasAcceptedEvidence(targetMin) || !HasAcceptedEvidence(targetMax))
                throw new InvalidOperationException("The sow BCS scale or target is invalid.");

            if (double.IsNaN(observedScore) || double.IsInfinity(observedScore) ||
                observedScore < scaleMin.Value || observedScore > scaleMax.Value ||
                Math.Abs(observedScore * 2d - Math.Round(observedScore * 2d)) > 0.0000001d)
                throw new ArgumentOutOfRangeException(nameof(observedScore),
                    "Sow BCS must be within the 1–5 scale and use half-point increments.");

            var status = observedScore < targetMin.Value
                ? SowBodyConditionStatus.BelowTarget
                : observedScore > targetMax.Value
                    ? SowBodyConditionStatus.AboveTarget
                    : SowBodyConditionStatus.WithinTarget;

            return new SowBodyConditionAssessment(sow.Id, stage, observedScore,
                scaleMin.Value, scaleMax.Value, targetMin.Value, targetMax.Value,
                status, scope);
        }

        private static bool HasAcceptedEvidence(SpeciesBiologyParameter parameter)
        {
            return parameter.EvidenceGrade == BiologicalEvidenceGrade.GovernmentOrUniversity ||
                parameter.EvidenceGrade == BiologicalEvidenceGrade.PeerReviewed;
        }
    }
}
