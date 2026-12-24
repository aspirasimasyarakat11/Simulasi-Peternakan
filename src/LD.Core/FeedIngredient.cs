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

        /// <summary>Dry matter delivered by a measured as-fed ration quantity.</summary>
        public double GetDryMatterKg(double quantityKgAsFed)
        {
            ValidateQuantity(quantityKgAsFed);
            return quantityKgAsFed * DryMatterFraction;
        }

        /// <summary>Metabolizable energy contributed by a measured as-fed quantity.</summary>
        public double GetMetabolizableEnergyMj(double quantityKgAsFed)
        {
            return GetDryMatterKg(quantityKgAsFed) * MetabolizableEnergyMjPerKgDm;
        }

        /// <summary>Crude protein contributed by a measured as-fed quantity.</summary>
        public double GetCrudeProteinGrams(double quantityKgAsFed)
        {
            return GetDryMatterKg(quantityKgAsFed) * CrudeProteinGramsPerKgDm;
        }

        /// <summary>Crude fibre contributed by a measured as-fed quantity.</summary>
        public double GetCrudeFiberGrams(double quantityKgAsFed)
        {
            return GetDryMatterKg(quantityKgAsFed) * CrudeFiberGramsPerKgDm;
        }

        /// <summary>Calcium contributed by a measured as-fed quantity.</summary>
        public double GetCalciumGrams(double quantityKgAsFed)
        {
            return GetDryMatterKg(quantityKgAsFed) * CalciumGramsPerKgDm;
        }

        /// <summary>Phosphorus contributed by a measured as-fed quantity.</summary>
        public double GetPhosphorusGrams(double quantityKgAsFed)
        {
            return GetDryMatterKg(quantityKgAsFed) * PhosphorusGramsPerKgDm;
        }

        private static void ValidateQuantity(double quantityKgAsFed)
        {
            if (double.IsNaN(quantityKgAsFed) || double.IsInfinity(quantityKgAsFed) || quantityKgAsFed < 0)
                throw new ArgumentOutOfRangeException(nameof(quantityKgAsFed));
        }

        private static void ValidateNonNegative(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}
