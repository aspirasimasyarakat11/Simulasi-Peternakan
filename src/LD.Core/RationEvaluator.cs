using System;
using System.Collections.Generic;

namespace LivestockDynasty.Core
{
    /// <summary>Evaluates daily ration nutrients. It does not infer species requirements.</summary>
    public sealed class RationEvaluator
    {
        public RationEvaluation Evaluate(IEnumerable<RationLine> ration, NutrientRequirements requirements)
        {
            if (ration == null) throw new ArgumentNullException(nameof(ration));
            if (requirements == null) throw new ArgumentNullException(nameof(requirements));

            double dm = 0, energy = 0, protein = 0, fiber = 0, calcium = 0, phosphorus = 0;
            decimal cost = 0;
            foreach (var line in ration)
            {
                if (line == null) throw new ArgumentException("Ration cannot contain null lines.", nameof(ration));
                var feed = line.Ingredient;
                double dryMatter = line.QuantityKgAsFed * feed.DryMatterFraction;
                dm += dryMatter;
                energy += dryMatter * feed.MetabolizableEnergyMjPerKgDm;
                protein += dryMatter * feed.CrudeProteinGramsPerKgDm;
                fiber += dryMatter * feed.CrudeFiberGramsPerKgDm;
                calcium += dryMatter * feed.CalciumGramsPerKgDm;
                phosphorus += dryMatter * feed.PhosphorusGramsPerKgDm;
                cost += (decimal)line.QuantityKgAsFed * feed.CostPerKgAsFed;
            }

            var issues = new List<string>();
            if (dm <= 0) issues.Add("ration_empty");
            if (dm < requirements.MinimumDryMatterKg) issues.Add("dry_matter_below_minimum");
            if (dm > requirements.MaximumDryMatterKg) issues.Add("dry_matter_above_maximum");
            if (energy < requirements.MinimumEnergyMj) issues.Add("energy_below_minimum");
            if (protein < requirements.MinimumCrudeProteinGrams) issues.Add("protein_below_minimum");
            if (fiber < requirements.MinimumCrudeFiberGrams) issues.Add("fiber_below_minimum");
            if (calcium < requirements.MinimumCalciumGrams) issues.Add("calcium_below_minimum");
            if (phosphorus < requirements.MinimumPhosphorusGrams) issues.Add("phosphorus_below_minimum");

            return new RationEvaluation(dm, energy, protein, fiber, calcium, phosphorus,
                cost, issues.Count == 0, issues.ToArray());
        }
    }
}
