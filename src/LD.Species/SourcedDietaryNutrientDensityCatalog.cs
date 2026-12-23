using System.Collections.Generic;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Research-only diet-density references for three species whose starter growth/nutrition
    /// coverage was missing. These are not daily intake requirements and are not gameplay-approved.
    /// </summary>
    public static class SourcedDietaryNutrientDensityCatalog
    {
        private const string ChickenTitle = "Good Practices in Poultry Production in South Asia";
        private const string ChickenUri = "https://www.fao.org/4/y4991e/y4991e00.pdf";
        private const string ChickenPublisher = "Food and Agriculture Organization of the United Nations";
        private const string DuckTitle = "Poultry: Duck — Growing";
        private const string DuckUri = "https://www.celkau.in/Animalhusbandry/duck/growing.php";
        private const string DuckPublisher = "Kerala Agricultural University Agri-Infotech Portal";
        private const string PigTitle = "Feed and Animal Management for Swine: Growing and Finishing Pigs";
        private const string PigUri = "https://directives.nrcs.usda.gov/sites/default/files2/1719834671/Nutrient%20Management%20190-03%2C%20Feed%20and%20Animal%20Management%20for%20Swine%20Growing%20and%20Finishing%20Pigs.pdf";
        private const string PigPublisher = "USDA Natural Resources Conservation Service";

        public static IReadOnlyList<DietaryNutrientDensityReference> CreateResearchReferences()
        {
            var items = new List<DietaryNutrientDensityReference>();

            // FAO tropical/subtropical commercial broiler reference; lysine is reported dietary total.
            Add(items, "chicken", "broiler", "starter-0-3-weeks",
                "Commercial broilers in tropical and subtropical production systems",
                "ME", 2900, 23, 1.20, "reported-total", 1.10, 0.50, "available",
                ChickenTitle, ChickenUri, ChickenPublisher);
            Add(items, "chicken", "broiler", "finisher-over-3-weeks",
                "Commercial broilers in tropical and subtropical production systems",
                "ME", 3000, 21, 0.95, "reported-total", 1.00, 0.45, "available",
                ChickenTitle, ChickenUri, ChickenPublisher);

            // KAU duck table; the source's as-fed diet values are retained as published.
            Add(items, "duck", "meat-or-egg-duck", "starter",
                "Duck starter diet; source table does not specify one universal breed",
                "ME", 2800, 20.5, 1.00, "reported-dietary", 1.00, 0.42, "available",
                DuckTitle, DuckUri, DuckPublisher);
            Add(items, "duck", "meat-or-egg-duck", "grower",
                "Duck grower diet; source table does not specify one universal breed",
                "ME", 2650, 16.5, 0.75, "reported-dietary", 1.00, 0.35, "available",
                DuckTitle, DuckUri, DuckPublisher);
            Add(items, "duck", "meat-or-egg-duck", "rearer",
                "Duck rearer diet; source table does not specify one universal breed",
                "ME", 2500, 15.0, 0.60, "reported-dietary", null, 0.35, "available",
                DuckTitle, DuckUri, DuckPublisher);
            Add(items, "duck", "layer-duck", "layer",
                "Laying ducks; source table does not specify one universal breed",
                "ME", 2650, 16.5, 0.75, "reported-dietary", 3.00, 0.35, "available",
                DuckTitle, DuckUri, DuckPublisher);

            // USDA NRCS grower-finisher table: NE and STTD lysine, not ME or total lysine.
            AddPig(items, "11-15-lb", 2448, 1.50, 0.85, 0.70);
            AddPig(items, "15-24-lb", 2448, 1.35, 0.80, 0.65);
            AddPig(items, "24-55-lb", 2412, 1.23, 0.70, 0.60);
            AddPig(items, "55-110-lb", 2475, 0.98, 0.66, 0.56);
            AddPig(items, "110-165-lb", 2475, 0.85, 0.59, 0.52);
            AddPig(items, "165-220-lb", 2475, 0.73, 0.52, 0.47);
            AddPig(items, "220-298-lb", 2475, 0.61, 0.46, 0.43);

            return items.AsReadOnly();
        }

        private static void AddPig(List<DietaryNutrientDensityReference> items,
            string weightBand, double netEnergy, double sttdLysine, double calcium, double totalPhosphorus)
        {
            Add(items, "pig", "grower-finisher", weightBand,
                "USDA NRCS grower-finisher pig body-weight band " + weightBand + "; diet at 90% dry matter",
                "NE", netEnergy, null, sttdLysine, "standardized-ileal-digestible",
                calcium, totalPhosphorus, "total",
                PigTitle, PigUri, PigPublisher);
        }

        private static void Add(List<DietaryNutrientDensityReference> items, string species,
            string animalClass, string stage, string population, string energySystem,
            double? energy, double? crudeProtein, double? lysine, string lysineBasis,
            double? calcium, double? phosphorus, string phosphorusBasis,
            string title, string uri, string publisher)
        {
            items.Add(new DietaryNutrientDensityReference(species, animalClass, stage, population,
                energySystem, energy, crudeProtein, lysine, lysineBasis, calcium, phosphorus,
                phosphorusBasis, title, uri, publisher,
                BiologicalEvidenceGrade.GovernmentOrUniversity, "research"));
        }
    }
}
