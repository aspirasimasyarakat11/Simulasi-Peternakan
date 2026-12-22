using System;

namespace LivestockDynasty.Core
{
    /// <summary>Daily nutrient target interval for a defined animal class and production stage.</summary>
    public sealed class NutrientRequirements
    {
        public string ProfileId { get; }
        public double MinimumDryMatterKg { get; }
        public double MaximumDryMatterKg { get; }
        public double MinimumEnergyMj { get; }
        public double MinimumCrudeProteinGrams { get; }
        public double MinimumCrudeFiberGrams { get; }
        public double MinimumCalciumGrams { get; }
        public double MinimumPhosphorusGrams { get; }

        public NutrientRequirements(string profileId, double minimumDryMatterKg,
            double maximumDryMatterKg, double minimumEnergyMj, double minimumCrudeProteinGrams,
            double minimumCrudeFiberGrams, double minimumCalciumGrams, double minimumPhosphorusGrams)
        {
            if (string.IsNullOrWhiteSpace(profileId)) throw new ArgumentException("Profile ID is required.", nameof(profileId));
            Validate(minimumDryMatterKg, nameof(minimumDryMatterKg));
            Validate(maximumDryMatterKg, nameof(maximumDryMatterKg));
            if (maximumDryMatterKg < minimumDryMatterKg)
                throw new ArgumentOutOfRangeException(nameof(maximumDryMatterKg));
            Validate(minimumEnergyMj, nameof(minimumEnergyMj));
            Validate(minimumCrudeProteinGrams, nameof(minimumCrudeProteinGrams));
            Validate(minimumCrudeFiberGrams, nameof(minimumCrudeFiberGrams));
            Validate(minimumCalciumGrams, nameof(minimumCalciumGrams));
            Validate(minimumPhosphorusGrams, nameof(minimumPhosphorusGrams));
            ProfileId = profileId.Trim();
            MinimumDryMatterKg = minimumDryMatterKg;
            MaximumDryMatterKg = maximumDryMatterKg;
            MinimumEnergyMj = minimumEnergyMj;
            MinimumCrudeProteinGrams = minimumCrudeProteinGrams;
            MinimumCrudeFiberGrams = minimumCrudeFiberGrams;
            MinimumCalciumGrams = minimumCalciumGrams;
            MinimumPhosphorusGrams = minimumPhosphorusGrams;
        }

        private static void Validate(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}
