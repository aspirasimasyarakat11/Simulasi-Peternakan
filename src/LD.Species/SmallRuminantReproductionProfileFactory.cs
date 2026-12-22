using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum SheepProductionType
    {
        Meat = 0,
        Wool = 1
    }

    /// <summary>
    /// Converts sourced goat/sheep gestation references into runtime profiles.
    /// Management-specific breeding ages, recovery, and litter bounds remain explicit inputs.
    /// </summary>
    public static class SmallRuminantReproductionProfileFactory
    {
        public static ReproductionProfile CreateGoatGestation(
            long minimumFemaleAgeHours, long minimumMaleAgeHours, long recoveryHours,
            int offspringMinimum, int offspringMaximum)
        {
            var profile = GoatBiologyProfileFactory.Create();
            return Create(profile, "gestation_average_days", "goat",
                minimumFemaleAgeHours, minimumMaleAgeHours, recoveryHours,
                offspringMinimum, offspringMaximum);
        }

        public static ReproductionProfile CreateSheepGestation(
            SheepProductionType productionType,
            long minimumFemaleAgeHours, long minimumMaleAgeHours, long recoveryHours,
            int offspringMinimum, int offspringMaximum)
        {
            if (!Enum.IsDefined(typeof(SheepProductionType), productionType))
                throw new ArgumentOutOfRangeException(nameof(productionType));
            var profile = SheepBiologyProfileFactory.Create();
            string parameterCode = productionType == SheepProductionType.Meat
                ? "meat_sheep_gestation_min_days" : "wool_sheep_gestation_min_days";
            string maximumCode = productionType == SheepProductionType.Meat
                ? "meat_sheep_gestation_max_days" : "wool_sheep_gestation_max_days";
            if (!profile.TryGetParameter(parameterCode, out var minimum) ||
                !profile.TryGetParameter(maximumCode, out var maximum))
                throw new InvalidOperationException("Sheep production-type gestation range is incomplete.");
            double midpoint = (minimum.Value + maximum.Value) / 2d;
            return CreateWithDays("sheep", midpoint, minimumFemaleAgeHours,
                minimumMaleAgeHours, recoveryHours, offspringMinimum, offspringMaximum);
        }

        private static ReproductionProfile Create(SpeciesBiologyProfile profile,
            string parameterCode, string speciesCode, long femaleAge, long maleAge,
            long recovery, int offspringMin, int offspringMax)
        {
            if (!profile.TryGetParameter(parameterCode, out var parameter))
                throw new InvalidOperationException("Species gestation reference is missing.");
            return CreateWithDays(speciesCode, parameter.Value, femaleAge, maleAge,
                recovery, offspringMin, offspringMax);
        }

        private static ReproductionProfile CreateWithDays(string speciesCode, double days,
            long femaleAge, long maleAge, long recovery, int offspringMin, int offspringMax)
        {
            if (days <= 0 || days > long.MaxValue / 24d)
                throw new InvalidOperationException("Gestation reference cannot be represented in simulation hours.");
            long hours = checked((long)Math.Round(days * 24d, MidpointRounding.AwayFromZero));
            return new ReproductionProfile(speciesCode, ReproductiveCycleType.Gestation,
                femaleAge, maleAge, hours, recovery, offspringMin, offspringMax);
        }
    }
}