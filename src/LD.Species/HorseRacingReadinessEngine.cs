using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum HorseRaceDistanceCategory
    {
        Sprint = 0,
        MiddleDistance = 1,
        Stamina = 2
    }

    public enum HorseRaceDistanceFit
    {
        Unknown = 0,
        GeneticMatch = 1,
        GeneticMismatch = 2,
        NotApplicable = 3
    }

    public sealed class HorseRaceReadinessAssessment
    {
        public AnimalId HorseId { get; }
        public bool CanEnterRace { get; }
        public HorseRaceDistanceFit DistanceFit { get; }
        public ThoroughbredDistanceAptitude GeneticAptitude { get; }
        public string BlockingReason { get; }
        public double MeasuredSpeedMetersPerSecond { get; }

        internal HorseRaceReadinessAssessment(AnimalId horseId, bool canEnter,
            HorseRaceDistanceFit fit, ThoroughbredDistanceAptitude aptitude,
            string reason, double measuredSpeed)
        {
            HorseId = horseId;
            CanEnterRace = canEnter;
            DistanceFit = fit;
            GeneticAptitude = aptitude;
            BlockingReason = reason;
            MeasuredSpeedMetersPerSecond = measuredSpeed;
        }
    }

    /// <summary>
    /// Race entry gate and genetic distance-fit hint. MSTN is not a win predictor;
    /// race eligibility also depends on current health, conditioning, age, and measured speed.
    /// </summary>
    public sealed class HorseRacingReadinessEngine
    {
        private readonly ThoroughbredRacingGeneticsAssessor _genetics =
            new ThoroughbredRacingGeneticsAssessor();

        public HorseRaceReadinessAssessment Assess(AnimalIdentity horse,
            AnimalLifecycleStatus lifecycle, GenotypeProfile genotype,
            bool genotypeLaboratoryTested, HorseRaceDistanceCategory raceCategory,
            long ageDays, long minimumRaceAgeDays, double healthScore,
            double fitnessScore, double minimumHealthScore, double minimumFitnessScore,
            double measuredSpeedMetersPerSecond)
        {
            if (horse == null) throw new ArgumentNullException(nameof(horse));
            if (horse.SpeciesCode != "horse") throw new InvalidOperationException("Race entry requires a horse.");
            if (!Enum.IsDefined(typeof(HorseRaceDistanceCategory), raceCategory))
                throw new ArgumentOutOfRangeException(nameof(raceCategory));
            ValidateScore(healthScore, nameof(healthScore));
            ValidateScore(fitnessScore, nameof(fitnessScore));
            ValidateScore(minimumHealthScore, nameof(minimumHealthScore));
            ValidateScore(minimumFitnessScore, nameof(minimumFitnessScore));
            if (ageDays < 0 || minimumRaceAgeDays < 0) throw new ArgumentOutOfRangeException(nameof(ageDays));
            if (double.IsNaN(measuredSpeedMetersPerSecond) ||
                double.IsInfinity(measuredSpeedMetersPerSecond) || measuredSpeedMetersPerSecond < 0)
                throw new ArgumentOutOfRangeException(nameof(measuredSpeedMetersPerSecond));

            var genetic = _genetics.Assess(horse, genotype, genotypeLaboratoryTested);
            HorseRaceDistanceFit fit = MapFit(genetic.Aptitude, raceCategory);
            string reason = null;
            if (lifecycle != AnimalLifecycleStatus.Alive) reason = "Horse is not alive.";
            else if (ageDays < minimumRaceAgeDays) reason = "Horse has not reached the configured race-entry age.";
            else if (healthScore < minimumHealthScore) reason = "Current health is below the competition threshold.";
            else if (fitnessScore < minimumFitnessScore) reason = "Current conditioning is below the competition threshold.";
            else if (measuredSpeedMetersPerSecond <= 0) reason = "A positive measured speed is required.";

            return new HorseRaceReadinessAssessment(horse.Id, reason == null, fit,
                genetic.Aptitude, reason, measuredSpeedMetersPerSecond);
        }

        private static HorseRaceDistanceFit MapFit(ThoroughbredDistanceAptitude aptitude,
            HorseRaceDistanceCategory category)
        {
            if (aptitude == ThoroughbredDistanceAptitude.NotApplicable)
                return HorseRaceDistanceFit.NotApplicable;
            if (aptitude == ThoroughbredDistanceAptitude.Unknown)
                return HorseRaceDistanceFit.Unknown;
            bool match =
                (aptitude == ThoroughbredDistanceAptitude.Sprint && category == HorseRaceDistanceCategory.Sprint) ||
                (aptitude == ThoroughbredDistanceAptitude.MiddleDistance && category == HorseRaceDistanceCategory.MiddleDistance) ||
                (aptitude == ThoroughbredDistanceAptitude.Stamina && category == HorseRaceDistanceCategory.Stamina);
            return match ? HorseRaceDistanceFit.GeneticMatch : HorseRaceDistanceFit.GeneticMismatch;
        }

        private static void ValidateScore(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0 || value > 100)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}