using System;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// One species' daily feeding workload assigned to a single worker.
    /// Work units per animal are an operational tuning input, not a biological ration value.
    /// </summary>
    public sealed class DailyFeedingWorkloadAssessment
    {
        public long SimulationDay { get; }
        public string SpeciesCode { get; }
        public int EligibleAnimalCount { get; }
        public int CompletedAnimalCount { get; }
        public int RemainingAnimalCount => EligibleAnimalCount - CompletedAnimalCount;
        public double WorkUnitsPerAnimal { get; }
        public double RequestedWorkUnits { get; }
        public double CompletedWorkUnits { get; }
        public double AssignedHours { get; }
        public double HoursUsed { get; }
        public double HoursRemaining { get; }
        public double EfficiencyMultiplier { get; }
        public bool IsComplete => RemainingAnimalCount == 0;

        internal DailyFeedingWorkloadAssessment(long simulationDay, string speciesCode,
            int eligibleAnimalCount, int completedAnimalCount, double workUnitsPerAnimal,
            double assignedHours, double hoursUsed, double efficiencyMultiplier)
        {
            SimulationDay = simulationDay;
            SpeciesCode = speciesCode;
            EligibleAnimalCount = eligibleAnimalCount;
            CompletedAnimalCount = completedAnimalCount;
            WorkUnitsPerAnimal = workUnitsPerAnimal;
            RequestedWorkUnits = eligibleAnimalCount * workUnitsPerAnimal;
            CompletedWorkUnits = completedAnimalCount * workUnitsPerAnimal;
            AssignedHours = assignedHours;
            HoursUsed = hoursUsed;
            HoursRemaining = Math.Max(0, assignedHours - hoursUsed);
            EfficiencyMultiplier = efficiencyMultiplier;
        }
    }

    /// <summary>
    /// Converts a daily species herd into whole-animal feeding jobs that fit one worker's
    /// assigned hours. It does not create feed quantities or claim species-specific biology.
    /// </summary>
    public static class DailyFeedingWorkloadAssessmentEngine
    {
        private const double Epsilon = 1e-9;

        public static DailyFeedingWorkloadAssessment Assess(long simulationDay,
            string speciesCode, int eligibleAnimalCount, double workUnitsPerAnimal,
            double assignedHours, double baseWorkUnitsPerHour, double skillLevel)
        {
            if (simulationDay < 0) throw new ArgumentOutOfRangeException(nameof(simulationDay));
            if (string.IsNullOrWhiteSpace(speciesCode))
                throw new ArgumentException("Species code is required.", nameof(speciesCode));
            if (eligibleAnimalCount < 0)
                throw new ArgumentOutOfRangeException(nameof(eligibleAnimalCount));
            ValidateFinitePositive(workUnitsPerAnimal, nameof(workUnitsPerAnimal));
            if (double.IsNaN(assignedHours) || double.IsInfinity(assignedHours) ||
                assignedHours < 0 || assignedHours > 24)
                throw new ArgumentOutOfRangeException(nameof(assignedHours),
                    "A daily assignment must be between zero and 24 hours.");
            ValidateFinitePositive(baseWorkUnitsPerHour, nameof(baseWorkUnitsPerHour));

            double efficiency = StaffWorkEstimate.EfficiencyFromSkill(skillLevel);
            double requestedUnits = eligibleAnimalCount * workUnitsPerAnimal;
            if (double.IsInfinity(requestedUnits))
                throw new ArgumentOutOfRangeException(nameof(eligibleAnimalCount));

            var estimate = StaffWorkEstimate.Calculate(requestedUnits, assignedHours,
                baseWorkUnitsPerHour, efficiency);
            int completedAnimals = eligibleAnimalCount == 0 ? 0 :
                (int)Math.Min(eligibleAnimalCount,
                    Math.Floor((estimate.CompletedWorkUnits + Epsilon) / workUnitsPerAnimal));
            double effectiveRate = baseWorkUnitsPerHour * efficiency;
            double hoursUsed = completedAnimals * workUnitsPerAnimal / effectiveRate;

            return new DailyFeedingWorkloadAssessment(simulationDay, speciesCode.Trim().ToLowerInvariant(),
                eligibleAnimalCount, completedAnimals, workUnitsPerAnimal,
                assignedHours, hoursUsed, efficiency);
        }

        private static void ValidateFinitePositive(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}
