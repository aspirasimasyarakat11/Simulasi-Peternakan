using System;

namespace LivestockDynasty.Species
{
    /// <summary>Resolves avian incubation duration from sourced species profile data.</summary>
    public static class AvianIncubationDurationResolver
    {
        public static long ResolveHours(SpeciesBiologyProfile profile, string variantCode = null)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            string parameterCode = "egg_incubation_days";
            if (string.Equals(variantCode, "muscovy", StringComparison.OrdinalIgnoreCase))
            {
                if (profile.SpeciesCode != "duck")
                    throw new InvalidOperationException("The Muscovy incubation variant is valid only for duck profiles.");
                parameterCode = "muscovy_egg_incubation_days";
            }
            else if (!string.IsNullOrWhiteSpace(variantCode))
            {
                throw new ArgumentException("Unknown avian incubation variant.", nameof(variantCode));
            }

            if (profile.SpeciesCode != "chicken" && profile.SpeciesCode != "duck")
                throw new InvalidOperationException("Incubation duration resolver accepts chicken and duck profiles only.");
            if (!profile.TryGetParameter(parameterCode, out var parameter))
                throw new InvalidOperationException($"Species profile '{profile.SpeciesCode}' does not define '{parameterCode}'.");
            if (parameter.UnitCode != "day" || parameter.Value <= 0)
                throw new InvalidOperationException("Incubation parameter must be a positive duration expressed in days.");

            double hours = parameter.Value * 24d;
            if (double.IsNaN(hours) || double.IsInfinity(hours) || hours > long.MaxValue)
                throw new InvalidOperationException("Incubation duration is outside the supported simulation range.");
            return checked((long)Math.Round(hours, MidpointRounding.AwayFromZero));
        }
    }
}
