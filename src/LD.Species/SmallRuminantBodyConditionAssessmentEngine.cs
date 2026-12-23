using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum SmallRuminantBodyConditionStage
    {
        FemalePreBreeding = 0,
        FemalePreParturition = 1,
        MalePreBreeding = 2
    }

    public enum SmallRuminantBodyConditionStatus
    {
        BelowTarget = 0,
        WithinTarget = 1,
        AboveTarget = 2
    }

    /// <summary>
    /// Manual, hands-on body-condition assessment for goats and sheep. The stage-specific
    /// target is a management reference, not a diagnosis or automatic visual estimate.
    /// </summary>
    public sealed class SmallRuminantBodyConditionAssessment
    {
        public AnimalId AnimalId { get; }
        public string SpeciesCode { get; }
        public SmallRuminantBodyConditionStage Stage { get; }
        public double ObservedScore { get; }
        public double ScaleMinimum { get; }
        public double ScaleMaximum { get; }
        public double TargetMinimum { get; }
        public double TargetMaximum { get; }
        public SmallRuminantBodyConditionStatus Status { get; }
        public string PopulationScope { get; }

        internal SmallRuminantBodyConditionAssessment(AnimalId animalId, string speciesCode,
            SmallRuminantBodyConditionStage stage, double observedScore, double scaleMinimum,
            double scaleMaximum, double targetMinimum, double targetMaximum,
            SmallRuminantBodyConditionStatus status, string populationScope)
        {
            AnimalId = animalId;
            SpeciesCode = speciesCode;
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

    public sealed class SmallRuminantBodyConditionAssessmentEngine
    {
        public SmallRuminantBodyConditionAssessment Assess(AnimalIdentity animal,
            double observedScore, SmallRuminantBodyConditionStage stage,
            SpeciesBiologyProfile profile)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (animal.SpeciesCode != "goat" && animal.SpeciesCode != "sheep")
                throw new InvalidOperationException("Small-ruminant body-condition assessment applies only to goats and sheep.");
            if (profile.SpeciesCode != animal.SpeciesCode)
                throw new InvalidOperationException("The biological profile must match the animal species.");

            string minimumCode;
            string maximumCode;
            string populationScope;
            switch (stage)
            {
                case SmallRuminantBodyConditionStage.FemalePreBreeding:
                    RequireSex(animal, AnimalSex.Female, "Female pre-breeding assessment requires a doe or ewe.");
                    minimumCode = "bcs_female_pre_breeding_min_score";
                    maximumCode = "bcs_female_pre_breeding_max_score";
                    populationScope = animal.SpeciesCode == "goat" ? "Does before breeding" : "Ewes before breeding";
                    break;
                case SmallRuminantBodyConditionStage.FemalePreParturition:
                    RequireSex(animal, AnimalSex.Female, "Pre-parturition assessment requires a doe or ewe.");
                    minimumCode = "bcs_female_pre_parturition_min_score";
                    maximumCode = "bcs_female_pre_parturition_max_score";
                    populationScope = animal.SpeciesCode == "goat" ? "Does before kidding" : "Ewes before lambing";
                    break;
                case SmallRuminantBodyConditionStage.MalePreBreeding:
                    RequireSex(animal, AnimalSex.Male, "Male pre-breeding assessment requires a buck or ram.");
                    minimumCode = "bcs_male_pre_breeding_min_score";
                    maximumCode = "bcs_male_pre_breeding_max_score";
                    populationScope = animal.SpeciesCode == "goat" ? "Bucks before breeding" : "Rams before breeding";
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(stage));
            }

            if (!profile.TryGetParameter("small_ruminant_bcs_min_score", out var scaleMin) ||
                !profile.TryGetParameter("small_ruminant_bcs_max_score", out var scaleMax) ||
                !profile.TryGetParameter(minimumCode, out var targetMin) ||
                !profile.TryGetParameter(maximumCode, out var targetMax))
                throw new InvalidOperationException("A complete stage-specific small-ruminant BCS profile is required.");

            if (scaleMin.UnitCode != "score" || scaleMax.UnitCode != "score" ||
                targetMin.UnitCode != "score" || targetMax.UnitCode != "score" ||
                scaleMin.Value >= scaleMax.Value || targetMin.Value < scaleMin.Value ||
                targetMax.Value > scaleMax.Value || targetMin.Value > targetMax.Value ||
                !HasAcceptedEvidence(scaleMin) || !HasAcceptedEvidence(scaleMax) ||
                !HasAcceptedEvidence(targetMin) || !HasAcceptedEvidence(targetMax))
                throw new InvalidOperationException("The small-ruminant BCS scale or target is invalid.");

            if (double.IsNaN(observedScore) || double.IsInfinity(observedScore) ||
                observedScore < scaleMin.Value || observedScore > scaleMax.Value ||
                Math.Abs(observedScore * 2d - Math.Round(observedScore * 2d)) > 0.0000001d)
                throw new ArgumentOutOfRangeException(nameof(observedScore),
                    "BCS must be within the 1–5 scale and use half-point increments.");

            var status = observedScore < targetMin.Value
                ? SmallRuminantBodyConditionStatus.BelowTarget
                : observedScore > targetMax.Value
                    ? SmallRuminantBodyConditionStatus.AboveTarget
                    : SmallRuminantBodyConditionStatus.WithinTarget;

            return new SmallRuminantBodyConditionAssessment(animal.Id, animal.SpeciesCode,
                stage, observedScore, scaleMin.Value, scaleMax.Value, targetMin.Value,
                targetMax.Value, status, populationScope);
        }

        private static void RequireSex(AnimalIdentity animal, AnimalSex requiredSex, string message)
        {
            if (animal.Sex != requiredSex) throw new InvalidOperationException(message);
        }

        private static bool HasAcceptedEvidence(SpeciesBiologyParameter parameter)
        {
            return parameter.EvidenceGrade == BiologicalEvidenceGrade.GovernmentOrUniversity ||
                parameter.EvidenceGrade == BiologicalEvidenceGrade.PeerReviewed;
        }
    }
}
