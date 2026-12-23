using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Evidence coverage map for all seven playable species. Entries intentionally remain
    /// research-only until numerical requirements, population fit, units, and safety are reviewed.
    /// </summary>
    public sealed class SpeciesNutritionEvidenceCatalog
    {
        private readonly List<SpeciesNutritionEvidenceRecord> _records =
            new List<SpeciesNutritionEvidenceRecord>();

        public IReadOnlyList<SpeciesNutritionEvidenceRecord> Records => _records.AsReadOnly();

        public void Add(SpeciesNutritionEvidenceRecord record)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            if (_records.Any(x =>
                string.Equals(x.SpeciesCode, record.SpeciesCode, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(x.AnimalClass, record.AnimalClass, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(x.ProductionStageScope, record.ProductionStageScope, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Nutrition evidence scope already exists.");
            _records.Add(record);
        }

        public IReadOnlyList<SpeciesNutritionEvidenceRecord> FindBySpecies(string speciesCode)
        {
            if (string.IsNullOrWhiteSpace(speciesCode))
                throw new ArgumentException("Species code is required.", nameof(speciesCode));
            return _records.Where(x => string.Equals(x.SpeciesCode, speciesCode.Trim(),
                StringComparison.OrdinalIgnoreCase)).ToList().AsReadOnly();
        }

        public IReadOnlyList<string> GetSpeciesWithoutEvidence()
        {
            string[] playable = { "cattle", "chicken", "goat", "sheep", "pig", "duck", "horse" };
            return playable.Where(code => !_records.Any(x =>
                string.Equals(x.SpeciesCode, code, StringComparison.OrdinalIgnoreCase))).ToList().AsReadOnly();
        }

        public static SpeciesNutritionEvidenceCatalog CreateResearchMap()
        {
            var catalog = new SpeciesNutritionEvidenceCatalog();
            const string cattleTitle = "Beef Cattle Nutrient Requirements";
            const string cattleUri = "https://extension.msstate.edu/publications/beef-cattle-nutrient-requirements";
            const string cattlePublisher = "Mississippi State University Extension Service";
            const string smallRuminantTitle = "Nutrition and feeding for sheep and goats";
            const string smallRuminantUri = "https://extension.oregonstate.edu/catalog/ec-1652-nutrition-feeding-sheep-goats";
            const string smallRuminantPublisher = "Oregon State University Extension Service";
            const string sheepTitle = "Sheep Nutrition";
            const string sheepUri = "https://pubs.nmsu.edu/_circulars/CR685/index.html";
            const string sheepPublisher = "New Mexico State University";
            const string chickenTitle = "Good Practices in Poultry Production in South Asia";
            const string chickenUri = "https://www.fao.org/4/y4991e/y4991e00.pdf";
            const string chickenPublisher = "Food and Agriculture Organization of the United Nations";
            const string pigTitle = "Feed and Animal Management for Swine: Growing and Finishing Pigs";
            const string pigUri = "https://directives.nrcs.usda.gov/sites/default/files2/1719834671/Nutrient%20Management%20190-03%2C%20Feed%20and%20Animal%20Management%20for%20Swine%20Growing%20and%20Finishing%20Pigs.pdf";
            const string pigPublisher = "USDA Natural Resources Conservation Service";
            const string duckTitle = "Poultry: Duck — Growing";
            const string duckUri = "https://www.celkau.in/Animalhusbandry/duck/growing.php";
            const string duckPublisher = "Kerala Agricultural University Agri-Infotech Portal";
            const string horseTitle = "Rations for Horses: Nutrients, Feedstuffs and Safety";
            const string horseUri = "https://extension.okstate.edu/fact-sheets/rations-for-horses-nutrients-feedstuffs-and-safety";
            const string horsePublisher = "Oklahoma State University Extension";

            catalog.Add(Create("cattle", "beef cattle", "growing, finishing, mature cow maintenance, pregnancy and lactation",
                "Beef cattle; requirements vary by body weight, target gain, frame, and production stage.",
                "Daily intake and nutrient requirement tables; TDN and crude-protein diet density; energy systems must remain explicit.",
                new[] { "dry-matter intake", "crude protein", "TDN", "net energy for maintenance", "net energy for gain", "calcium", "phosphorus" },
                new[] { "Not a universal cattle breed target.", "Do not convert TDN to ME or NE without a documented conversion model.", "Dairy cattle require separate validated references." },
                cattleTitle, cattleUri, cattlePublisher));

            catalog.Add(Create("chicken", "commercial broiler", "starter and finisher",
                "Commercial broilers in tropical and subtropical production systems.",
                "Dietary nutrient density; energy reported as metabolizable energy; amino-acid basis must be preserved.",
                new[] { "metabolizable energy", "crude protein", "lysine", "calcium", "available phosphorus" },
                new[] { "Does not cover layer, breeder, native, or every broiler strain.", "Do not reinterpret total lysine as digestible lysine." },
                chickenTitle, chickenUri, chickenPublisher));

            catalog.Add(Create("goat", "meat and dairy goats", "growing kids, dry does, bucks, pregnancy and lactation",
                "General goat classes; source guidance is not breed-specific.",
                "Dietary crude protein and total digestible nutrients; class-specific intake examples.",
                new[] { "feed intake", "crude protein", "TDN", "forage", "water", "minerals" },
                new[] { "Not a breed-specific Kacang or Peranakan Etawah target.", "Copper and other mineral safety need local and species-specific review.", "Do not convert TDN to ME without a documented method." },
                smallRuminantTitle, smallRuminantUri, smallRuminantPublisher));

            catalog.Add(Create("sheep", "mature ewes and growing lambs", "maintenance, breeding, pregnancy, lambing and suckling",
                "Small-, medium-, and large-frame ewe examples plus growing lamb guidance.",
                "Daily dry-matter intake, TDN, crude protein, calcium and phosphorus; body-weight-specific tables.",
                new[] { "dry-matter intake", "TDN", "crude protein", "calcium", "phosphorus", "growth stage" },
                new[] { "Use as guideline tables, not rigid standards.", "Frame size, litter size, forage quality and local conditions change needs.", "Do not use sheep mineral formulation for goats without review." },
                sheepTitle, sheepUri, sheepPublisher));

            catalog.Add(Create("pig", "growing and finishing pigs", "11-15 lb through 220-298 lb body-weight bands",
                "USDA NRCS grower-finisher weight bands; diet basis is stated in the source.",
                "Net energy and standardized ileal digestible lysine; calcium and total phosphorus.",
                new[] { "net energy", "standardized ileal digestible lysine", "calcium", "total phosphorus", "body-weight band" },
                new[] { "Does not cover sow gestation, lactation, boars or piglets outside listed weight bands.", "Do not substitute ME for NE or total lysine for STTD lysine." },
                pigTitle, pigUri, pigPublisher));

            catalog.Add(Create("duck", "meat and egg ducks", "starter, grower, rearer and layer",
                "General duck diet tables; breed/population is not universally specified.",
                "Dietary nutrient density; source-specific as-fed/dry-matter basis must be retained.",
                new[] { "metabolizable energy", "crude protein", "lysine", "calcium", "phosphorus" },
                new[] { "Not a breed-specific Pekin, Mojosari or other local duck standard.", "Source stage definitions and nutrient bases require verification before gameplay approval." },
                duckTitle, duckUri, duckPublisher));

            catalog.Add(Create("horse", "light horses", "maintenance, growth, pregnancy, lactation and work",
                "Baseline tables commonly use a mature-weight reference horse; work and body size alter requirements.",
                "Daily digestible energy, crude protein, calcium and phosphorus; diet concentrations depend on expected intake.",
                new[] { "digestible energy", "crude protein", "calcium", "phosphorus", "growth", "pregnancy", "lactation", "exercise" },
                new[] { "Not a universal horse breed or racehorse performance diet.", "Racing workload, body condition, forage analysis and individual weight require separate calibration.", "Do not treat digestible energy as metabolizable energy." },
                horseTitle, horseUri, horsePublisher));

            return catalog;
        }

        private static SpeciesNutritionEvidenceRecord Create(string species, string animalClass,
            string stage, string population, string basis, IEnumerable<string> metrics,
            IEnumerable<string> limitations, string title, string uri, string publisher)
        {
            return new SpeciesNutritionEvidenceRecord(species, animalClass, stage, population,
                basis, metrics, limitations, title, uri, publisher,
                BiologicalEvidenceGrade.GovernmentOrUniversity, "research");
        }
    }
}