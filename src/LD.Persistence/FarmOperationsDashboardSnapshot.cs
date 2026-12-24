using System.Collections.Generic;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Combined farm-wide cash dashboard and species-attributed realized operating results.
    /// Farm-wide totals remain authoritative; species rows are a narrower attribution view.
    /// </summary>
    public sealed class FarmOperationsDashboardSnapshot
    {
        public FarmEconomicDashboardSnapshot FarmFinance { get; }
        public IReadOnlyList<SpeciesOperatingResult> SpeciesOperatingResults { get; }\n        public IReadOnlyList<AnimalRealizedProfitabilityHistoryReport> AnimalRealizedProfitabilityResults { get; }

        /// <summary>
        /// True because payroll, utilities, rent and other shared costs are not allocated
        /// to individual species by the current accounting model.
        /// </summary>
        public bool SharedCostsRemainUnallocated => true;

        /// <summary>Explains the different coverage of the two financial views.</summary>
        public string AccountingCoverageNote =>
            "Species results include realized production sales and settled direct feed/veterinary costs only. " +
            "Farm-wide operating totals may also include payroll, utilities and other costs; " +
            "these shared or unattributed costs are not allocated to species.";

        internal FarmOperationsDashboardSnapshot(
            FarmEconomicDashboardSnapshot farmFinance,
            IReadOnlyList<SpeciesOperatingResult> speciesOperatingResults,\n            IReadOnlyList<AnimalRealizedProfitabilityHistoryReport> animalRealizedProfitabilityResults)
        {
            FarmFinance = farmFinance;
            SpeciesOperatingResults = speciesOperatingResults;\n            AnimalRealizedProfitabilityResults = animalRealizedProfitabilityResults;
        }
    }
}