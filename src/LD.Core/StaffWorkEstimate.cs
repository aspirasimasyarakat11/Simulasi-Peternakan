using System;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Deterministic estimate of work completed by one assigned staff member.
    /// Work units are caller-defined (for example, animal-heads fed or square metres cleaned).
    /// This is a capacity estimate, not proof that an operation was actually performed.
    /// </summary>
    public sealed class StaffWorkEstimate
    {
        public double RequestedWorkUnits { get; }
        public double CompletedWorkUnits { get; }
        public double RemainingWorkUnits { get; }
        public double AssignedHours { get; }
        public double HoursUsed { get; }
        public double HoursRemaining { get; }
        public double EfficiencyMultiplier { get; }
        public bool IsComplete => RemainingWorkUnits <= 1e-9;

        private StaffWorkEstimate(double requestedWorkUnits, double completedWorkUnits,
            double assignedHours, double hoursUsed, double efficiencyMultiplier)
        {
            RequestedWorkUnits = requestedWorkUnits;
            CompletedWorkUnits = completedWorkUnits;
            RemainingWorkUnits = Math.Max(0, requestedWorkUnits - completedWorkUnits);
            AssignedHours = assignedHours;
            HoursUsed = hoursUsed;
            HoursRemaining = Math.Max(0, assignedHours - hoursUsed);
            EfficiencyMultiplier = efficiencyMultiplier;
        }

        /// <summary>Maps the existing 0-100 staff skill scale to the shared 0.75-1.25 multiplier.</summary>
        public static double EfficiencyFromSkill(double skillLevel)
        {
            ValidateFiniteRange(skillLevel, 0, 100, nameof(skillLevel));
            return 0.75 + skillLevel / 200.0;
        }

        /// <summary>
        /// Estimates capped task throughput. The base rate is measured at multiplier 1.0;
        /// no partial task is rounded up and unused hours remain available to the caller.
        /// </summary>
        public static StaffWorkEstimate Calculate(double requestedWorkUnits, double assignedHours,
            double baseWorkUnitsPerHour, double efficiencyMultiplier)
        {
            ValidateFiniteNonNegative(requestedWorkUnits, nameof(requestedWorkUnits));
            ValidateFiniteNonNegative(assignedHours, nameof(assignedHours));
            ValidateFiniteNonNegative(baseWorkUnitsPerHour, nameof(baseWorkUnitsPerHour));
            ValidateFiniteNonNegative(efficiencyMultiplier, nameof(efficiencyMultiplier));
            if (efficiencyMultiplier <= 0)
                throw new ArgumentOutOfRangeException(nameof(efficiencyMultiplier));
            if (requestedWorkUnits > 0 && baseWorkUnitsPerHour <= 0)
                throw new ArgumentOutOfRangeException(nameof(baseWorkUnitsPerHour));

            if (requestedWorkUnits == 0 || assignedHours == 0)
                return new StaffWorkEstimate(requestedWorkUnits, 0, assignedHours, 0, efficiencyMultiplier);

            double rate = baseWorkUnitsPerHour * efficiencyMultiplier;
            if (double.IsInfinity(rate) || rate <= 0)
                throw new ArgumentOutOfRangeException(nameof(efficiencyMultiplier), "Effective work rate must be finite and positive.");
            double capacity = assignedHours * rate;
            if (double.IsInfinity(capacity)) capacity = double.MaxValue;
            double completed = Math.Min(requestedWorkUnits, capacity);
            double hoursUsed = completed / rate;
            return new StaffWorkEstimate(requestedWorkUnits, completed, assignedHours, hoursUsed, efficiencyMultiplier);
        }

        public static StaffWorkEstimate CalculateForSkill(double requestedWorkUnits, double assignedHours,
            double baseWorkUnitsPerHour, double skillLevel) =>
            Calculate(requestedWorkUnits, assignedHours, baseWorkUnitsPerHour, EfficiencyFromSkill(skillLevel));

        private static void ValidateFiniteNonNegative(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
                throw new ArgumentOutOfRangeException(name);
        }

        private static void ValidateFiniteRange(double value, double min, double max, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < min || value > max)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}