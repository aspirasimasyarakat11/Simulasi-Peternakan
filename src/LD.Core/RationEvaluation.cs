namespace LivestockDynasty.Core
{
    public sealed class RationEvaluation
    {
        public double DryMatterKg { get; }
        public double EnergyMj { get; }
        public double CrudeProteinGrams { get; }
        public double CrudeFiberGrams { get; }
        public double CalciumGrams { get; }
        public double PhosphorusGrams { get; }
        public decimal TotalCost { get; }
        public bool MeetsRequirements { get; }
        public string[] Issues { get; }

        internal RationEvaluation(double dryMatterKg, double energyMj, double crudeProteinGrams,
            double crudeFiberGrams, double calciumGrams, double phosphorusGrams,
            decimal totalCost, bool meetsRequirements, string[] issues)
        {
            DryMatterKg = dryMatterKg;
            EnergyMj = energyMj;
            CrudeProteinGrams = crudeProteinGrams;
            CrudeFiberGrams = crudeFiberGrams;
            CalciumGrams = calciumGrams;
            PhosphorusGrams = phosphorusGrams;
            TotalCost = totalCost;
            MeetsRequirements = meetsRequirements;
            Issues = issues;
        }
    }
}
