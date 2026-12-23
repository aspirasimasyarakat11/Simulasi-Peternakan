using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum HorseBodyConditionStage
    {
        GeneralAdult = 0,
        EnduranceOrFlatRacing = 1
    }

    public enum HorseBodyConditionStatus
    {
        BelowReference = 0,
        WithinReference = 1,
        AboveReference = 2
    }

    /// <summary>
    /// Manual Henneke body-condition assessment. It must use visual appraisal and palpation;
    /// this engine does not infer fat cover from a 3D model or body weight alone.
    /// </summary>
    public sealed class HorseBodyConditionAssessment
    {
        public AnimalId HorseId { get; }
        public HorseBodyConditionStage Stage { get; }
        public double ObservedScore { get; }
        public double ScaleMinimum { get; }
        public double ScaleMaximum { get; }
        public double ReferenceMinimum { get; }
        public double ReferenceMaximum { get; }
        public HorseBodyConditionStatus Status { get; }
        public string PopulationScope { get; }

        internal HorseBodyConditionAssessment(AnimalId horseId, HorseBodyConditionStage stage,
            double score, double scaleMin, double scaleMax, double referenceMin,
            double referenceMax, HorseBodyConditionStatus status, string scope)
        {
            HorseId = horseId;
            Stage = stage;
            ObservedScore = score;
            ScaleMinimum = scaleMin;
            ScaleMaximum = scaleMax;
            ReferenceMinimum = referenceMin;
            ReferenceMaximum = referenceMax;
            Status = status;
            PopulationScope = scope;
        }
    }

    public sealed class HorseBodyConditionAssessmentEngine
    {
        public HorseBodyConditionAssessment Assess(AnimalIdentity horse, double observedScore,
            HorseBodyConditionStage stage, SpeciesBiologyProfile horseProfile)
        {
            if (horse == null) throw new ArgumentNullException(nameof(horse));
            if (horseProfile == null) throw new ArgumentNullException(nameof(horseProfile));
            if (horse.SpeciesCode != "horse" || horseProfile.SpeciesCode != "horse")
                throw new InvalidOperationException("Horse body-condition assessment requires a horse identity and profile.");

            var scaleMin = Required(horseProfile, "horse_bcs_min_score");
            var scaleMax = Required(horseProfile, "horse_bcs_max_score");
            string minCode;
            string maxCode;
            string scope;
            switch (stage)
            {
                case HorseBodyConditionStage.GeneralAdult:
                    minCode = "horse_bcs_general_min_score";
                    maxCode = "horse_bcs_general_max_score";
                    scope = "Most adult horses; discipline may change preferred score";
                    break;
                case HorseBodyConditionStage.EnduranceOrFlatRacing:
                    minCode = "horse_bcs_endurance_racing_min_score";
                    maxCode = "horse_bcs_endurance_racing_max_score";
                    scope = "Endurance and flat-racing horses";
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(stage));
            }

            var referenceMin = Required(horseProfile, minCode);
            var referenceMax = Required(horseProfile, maxCode);
            if (scaleMin.Value >= scaleMax.Value ||
                referenceMin.Value < scaleMin.Value ||
                referenceMax.Value > scaleMax.Value ||
                referenceMin.Value > referenceMax.Value)
                throw new InvalidOperationException("Horse BCS reference range is invalid.");

            if (double.IsNaN(observedScore) || double.IsInfinity(observedScore) ||
                observedScore < scaleMin.Value || observedScore > scaleMax.Value)
                throw new ArgumentOutOfRangeException(nameof(observedScore));

            var status = observedScore < referenceMin.Value
                ? HorseBodyConditionStatus.BelowReference
                : observedScore > referenceMax.Value
                    ? HorseBodyConditionStatus.AboveReference
                    : HorseBodyConditionStatus.WithinReference;

            return new HorseBodyConditionAssessment(horse.Id, stage, observedScore,
                scaleMin.Value, scaleMax.Value, referenceMin.Value, referenceMax.Value,
                status, scope);
        }

        private static SpeciesBiologyParameter Required(SpeciesBiologyProfile profile, string code)
        {
            if (!profile.TryGetParameter(code, out var parameter) ||
                parameter.UnitCode != "score" ||
                (parameter.EvidenceGrade != BiologicalEvidenceGrade.GovernmentOrUniversity &&
                 parameter.EvidenceGrade != BiologicalEvidenceGrade.PeerReviewed))
                throw new InvalidOperationException("A sourced horse BCS parameter is missing or invalid: " + code);
            return parameter;
        }
    }
}
