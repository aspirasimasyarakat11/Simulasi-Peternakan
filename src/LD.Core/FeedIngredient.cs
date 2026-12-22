using System;

namespace LivestockDynasty.Core
{
    /// <summary>Nutrient composition expressed per kg of dry matter.</summary>
    public sealed class FeedIngredient
    {
        public string IngredientId { get; }
        public double DryMatterFraction { get; }
        public double MetabolizableEnergyMjPerKgDm { get; }
        public double CrudeProteinGramsPerKgDm { get; }
        public double CrudeFiberGramsPerKgDm { get; }
        public double CalciumGramsPerKgDm { get; }
        public double PhosphorusGramsPerKgDm { get; }
        public decimal CostPerKgAsFed { get; }

        public FeedIngredient(string ingredientId, double dryMatterFraction,
            double metabolizableEnergyMjPerKgDm, double crudeProteinGramsPerKgDm,
            double crudeFiberGramsPerKgDm, double calciumGramsPerKgDm,
            double phosphorusGramsPerKgDm, decimal costPerKgAsFed)
        {
            if (string.IsNullOrWhiteSpace(ingredientId)) throw new ArgumentException("Ingredient ID is required.", nameof(ingredientId));
            if (dryMatterFraction <= 0 || dryMatterFraction > 1 || double.IsNaN(dryMatterFraction))
                throw new ArgumentOutOfRangeException(nameof(dryMatterFraction));
            ValidateNonNegative(metabolizableEnergyMjPerKgDm, nameof(metabolizableEnergyMjPerKgDm));
            ValidateNonNegative(crudeProteinGramsPerKgDm, nameof(crudeProteinGramsPerKgDm));
            ValidateNonNegative(crudeFiberGramsPerKgDm, nameof(crudeFiberGramsPerKgDm));
            ValidateNonNegative(calciumGramsPerKgDm, nameof(calciumGramsPerKgDm));
            ValidateNonNegative(phosphorusGramsPerKgDm, nameof(phosphorusGramsPerKgDm));
            if (costPerKgAsFed < 0) throw new ArgumentOutOfRangeException(nameof(costPerKgAsFed));
            IngredientId = ingredientId.Trim();
            DryMatterFraction = dryMatterFraction;
            MetabolizableEnergyMjPerKgDm = metabolizableEnergyMjPerKgDm;
            CrudeProteinGramsPerKgDm = crudeProteinGramsPerKgDm;
            CrudeFiberGramsPerKgDm = crudeFiberGramsPerKgDm;
            CalciumGramsPerKgDm = calciumGramsPerKgDm;
            PhosphorusGramsPerKgDm = phosphorusGramsPerKgDm;
            CostPerKgAsFed = costPerKgAsFed;
        }

        private static void ValidateNonNegative(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}
