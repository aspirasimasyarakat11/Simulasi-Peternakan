using System;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Joins existing water and ambient-environment assessments only when their population
    /// scope agrees exactly. It does not combine readings into a heat-stress index or diagnosis.
    /// </summary>
    public sealed class AnimalCareResourceSignalEngine
    {
        public AnimalCareResourceSignals Combine(WaterProvisionAssessment water,
            EnvironmentalRangeAssessment environment)
        {
            if (water == null) throw new ArgumentNullException(nameof(water));
            if (environment == null) throw new ArgumentNullException(nameof(environment));
            Match(water.SpeciesCode, environment.SpeciesCode, "species");
            Match(water.Breed, environment.Breed, "breed");
            Match(water.AnimalClass, environment.AnimalClass, "animal class");
            Match(water.ProductionStage, environment.ProductionStage, "production stage");
            return new AnimalCareResourceSignals(water, environment);
        }

        private static void Match(string expected, string actual, string scope)
        {
            if (!string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Water and environment assessments do not match " + scope + ".");
        }
    }
}
