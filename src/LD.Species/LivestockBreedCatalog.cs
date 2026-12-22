using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Species
{
    /// <summary>Production-purpose tags are descriptive, not exclusive biological limits.</summary>
    public sealed class LivestockBreedDefinition
    {
        private readonly string[] _purposes;
        public string BreedId { get; }
        public string SpeciesCode { get; }
        public string DisplayName { get; }
        public string OriginRegion { get; }
        public IReadOnlyList<string> ProductionPurposes => Array.AsReadOnly(_purposes);
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }
        public string Notes { get; }

        public LivestockBreedDefinition(string breedId, string speciesCode, string displayName,
            string originRegion, IEnumerable<string> productionPurposes, string sourceTitle,
            string sourceUri, string sourcePublisher, BiologicalEvidenceGrade evidenceGrade,
            string notes = null)
        {
            if (string.IsNullOrWhiteSpace(breedId)) throw new ArgumentException("Breed ID is required.", nameof(breedId));
            if (!SpeciesCodeRules.IsPlayable(speciesCode)) throw new ArgumentException("Breed must belong to one of the seven playable species.", nameof(speciesCode));
            if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Display name is required.", nameof(displayName));
            if (productionPurposes == null) throw new ArgumentNullException(nameof(productionPurposes));
            _purposes = productionPurposes.Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim().ToLowerInvariant()).Distinct(StringComparer.Ordinal).ToArray();
            if (_purposes.Length == 0) throw new ArgumentException("At least one production purpose is required.", nameof(productionPurposes));
            if (string.IsNullOrWhiteSpace(sourceTitle) || string.IsNullOrWhiteSpace(sourcePublisher))
                throw new ArgumentException("Source title and publisher are required.");
            if (!Uri.TryCreate(sourceUri, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("A valid HTTP(S) source URI is required.", nameof(sourceUri));
            if (!Enum.IsDefined(typeof(BiologicalEvidenceGrade), evidenceGrade))
                throw new ArgumentOutOfRangeException(nameof(evidenceGrade));

            BreedId = breedId.Trim();
            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            DisplayName = displayName.Trim();
            OriginRegion = string.IsNullOrWhiteSpace(originRegion) ? null : originRegion.Trim();
            SourceTitle = sourceTitle.Trim();
            SourceUri = uri.AbsoluteUri;
            SourcePublisher = sourcePublisher.Trim();
            EvidenceGrade = evidenceGrade;
            Notes = notes == null ? null : notes.Trim();
        }
    }

    /// <summary>Curated starter catalogue. Breed traits are sourced; missing quantitative traits remain unassigned.</summary>
    public sealed class LivestockBreedCatalog
    {
        private readonly Dictionary<string, LivestockBreedDefinition> _breeds =
            new Dictionary<string, LivestockBreedDefinition>(StringComparer.OrdinalIgnoreCase);

        public int Count => _breeds.Count;
        public IReadOnlyCollection<LivestockBreedDefinition> All => _breeds.Values.ToArray();

        public void Register(LivestockBreedDefinition breed)
        {
            if (breed == null) throw new ArgumentNullException(nameof(breed));
            if (_breeds.ContainsKey(breed.SpeciesCode + ":" + breed.BreedId))
                throw new InvalidOperationException("Breed ID already exists for this species.");
            _breeds.Add(breed.SpeciesCode + ":" + breed.BreedId, breed);
        }

        public bool TryGet(string speciesCode, string breedId, out LivestockBreedDefinition breed)
        {
            if (string.IsNullOrWhiteSpace(speciesCode) || string.IsNullOrWhiteSpace(breedId))
            {
                breed = null;
                return false;
            }
            return _breeds.TryGetValue(speciesCode.Trim() + ":" + breedId.Trim(), out breed);
        }

        public IReadOnlyList<LivestockBreedDefinition> GetBySpecies(string speciesCode)
        {
            if (string.IsNullOrWhiteSpace(speciesCode)) return Array.Empty<LivestockBreedDefinition>();
            return _breeds.Values.Where(x => x.SpeciesCode.Equals(speciesCode.Trim(),
                StringComparison.OrdinalIgnoreCase)).OrderBy(x => x.DisplayName).ToArray();
        }
    }

    public static class DefaultLivestockBreedCatalog
    {
        private const string CattleBeefTitle = "So You Want to Raise Beef Cattle?";
        private const string CattleBeefUri = "https://extension.psu.edu/so-you-want-to-raise-beef-cattle";
        private const string CattleDairyTitle = "Dairy Cattle Reproduction and Genetics";
        private const string CattleDairyUri = "https://extension.psu.edu/animals-and-livestock/dairy/reproduction-and-genetics";
        private const string ChickenLayerTitle = "Raising layer chicks and pullets";
        private const string ChickenLayerUri = "https://extension.umn.edu/agriculture/animals-and-livestock/poultry/raising-layer-chicks-and-pullets";
        private const string ChickenMeatTitle = "Raising chickens for meat";
        private const string ChickenMeatUri = "https://extension.umn.edu/agriculture/animals-and-livestock/poultry/raising-chickens-for-meat";
        private const string PoultryGeneticsTitle = "Poultry Reproduction and Genetics";
        private const string PoultryGeneticsUri = "https://extension.psu.edu/animals-and-livestock/poultry/reproduction-and-genetics";
        private const string GoatTitle = "Goat Reproduction and Genetics";
        private const string GoatUri = "https://extension.psu.edu/animals-and-livestock/goats/reproduction-and-genetics";
        private const string SheepTitle = "Sheep Reproduction and Genetics";
        private const string SheepUri = "https://extension.psu.edu/animals-and-livestock/sheep/reproduction-and-genetics";
        private const string PigTitle = "So You Want to Raise Hogs?";
        private const string PigUri = "https://extension.psu.edu/so-you-want-to-raise-hogs";
        private const string DuckTitle = "Domestic Ducks";
        private const string DuckUri = "https://www.vet.cornell.edu/animal-health-diagnostic-center/programs/duck-research-laboratory/domestic-ducks";
        private const string HorseTitle = "The Joy of Farm Watching: A Roadside Guide to Pennsylvania Agriculture";
        private const string HorseUri = "https://extension.psu.edu/the-joy-of-farm-watching-a-roadside-guide-to-pennsylvania-agriculture";

        public static LivestockBreedCatalog Create()
        {
            var catalog = new LivestockBreedCatalog();

            Add(catalog, "angus", "cattle", "Angus", "Scotland",
                new[] { "beef", "terminal", "carcass" }, CattleBeefTitle, CattleBeefUri,
                "Penn State Extension", "Common beef breed; detailed EPDs remain breed-association data.");
            Add(catalog, "simmental", "cattle", "Simmental", "Switzerland",
                new[] { "beef", "maternal", "terminal" }, CattleBeefTitle, CattleBeefUri,
                "Penn State Extension", "Beef breed listed in extension guidance; role depends on line and selection.");
            Add(catalog, "charolais", "cattle", "Charolais", "France",
                new[] { "beef", "terminal" }, CattleBeefTitle, CattleBeefUri,
                "Penn State Extension", "Beef breed listed in extension guidance.");
            Add(catalog, "holstein", "cattle", "Holstein", "Netherlands / Germany",
                new[] { "dairy", "milk" }, CattleDairyTitle, CattleDairyUri,
                "Penn State Extension", "Major dairy breed; yield and body traits require line-specific data.");
            Add(catalog, "brahman", "cattle", "Brahman", "United States; zebu ancestry",
                new[] { "beef", "heat-adapted" }, "Beef cattle genetics",
                "https://extension.umn.edu/agriculture/animals-and-livestock/beef/beef-cattle-genetics",
                "University of Minnesota Extension", "Brahman-influenced cattle are noted for heat tolerance in crossbreeding examples.");

            Add(catalog, "white-leghorn", "chicken", "White Leghorn", "Italy",
                new[] { "egg", "layer" }, ChickenLayerTitle, ChickenLayerUri,
                "University of Minnesota Extension", "Small-bodied commercial egg layer; exact strain performance varies.");
            Add(catalog, "cornish-cross", "chicken", "Cornish Cross", "Commercial hybrid",
                new[] { "meat", "broiler" }, ChickenMeatTitle, ChickenMeatUri,
                "University of Minnesota Extension", "Fast-growing commercial meat cross; not a true-breeding heritage breed.");
            Add(catalog, "rhode-island-red", "chicken", "Rhode Island Red", "United States",
                new[] { "dual-purpose", "egg", "meat" }, PoultryGeneticsTitle, PoultryGeneticsUri,
                "Penn State Extension", "Extension identifies this breed as suitable for both meat and egg production.");
            Add(catalog, "australorp", "chicken", "Australorp", "Australia",
                new[] { "egg", "layer" }, PoultryGeneticsTitle, PoultryGeneticsUri,
                "Penn State Extension", "Identified as a strong egg-producing breed.");
            Add(catalog, "plymouth-rock", "chicken", "Plymouth Rock", "United States",
                new[] { "dual-purpose", "egg", "meat" }, PoultryGeneticsTitle, PoultryGeneticsUri,
                "Penn State Extension", "Listed among dual-purpose and meat/egg breeds.");

            Add(catalog, "boer", "goat", "Boer", "South Africa",
                new[] { "meat", "growth", "carcass" }, "Meat Goat Production", "https://extension.psu.edu/meat-goat-production",
                "Penn State Extension", "Heavily muscled meat breed; coat pattern often white body/red head but varies.");
            Add(catalog, "kiko", "goat", "Kiko", "New Zealand",
                new[] { "meat", "survivability", "growth" }, "Meat Goat Production", "https://extension.psu.edu/meat-goat-production",
                "Penn State Extension", "Selected for survivability and growth; no single common coat pattern.");
            Add(catalog, "saanen", "goat", "Saanen", "Switzerland",
                new[] { "dairy", "milk" }, GoatTitle, GoatUri,
                "Penn State Extension", "Recognized dairy goat breed.");
            Add(catalog, "angora", "goat", "Angora", "Türkiye",
                new[] { "fiber", "mohair" }, "Meat Goat Production", "https://extension.psu.edu/meat-goat-production",
                "Penn State Extension", "Primary purpose is mohair production.");

            Add(catalog, "suffolk", "sheep", "Suffolk", "United Kingdom",
                new[] { "meat", "terminal", "growth" }, SheepTitle, SheepUri,
                "Penn State Extension", "Known for lamb conformation and growth.");
            Add(catalog, "merino", "sheep", "Merino", "Spain",
                new[] { "wool", "fine-fiber" }, SheepTitle, SheepUri,
                "Penn State Extension", "Produces fine-quality wool.");
            Add(catalog, "dorper", "sheep", "Dorper", "South Africa",
                new[] { "meat", "hair-sheep" }, "So You Want to Raise Sheep or Goats?",
                "https://extension.psu.edu/so-you-want-to-raise-sheep-or-goats",
                "Penn State Extension", "Hair sheep breed used primarily for meat.");
            Add(catalog, "east-friesian", "sheep", "East Friesian", "Germany / Netherlands",
                new[] { "dairy", "milk" }, SheepTitle, SheepUri,
                "Penn State Extension", "Recognized dairy sheep breed with high milk yield.");

            Add(catalog, "landrace", "pig", "Landrace", "Denmark",
                new[] { "maternal", "reproduction" }, PigTitle, PigUri,
                "Penn State Extension", "Classified as a maternal breed type.");
            Add(catalog, "yorkshire", "pig", "Yorkshire", "United Kingdom",
                new[] { "maternal", "reproduction" }, PigTitle, PigUri,
                "Penn State Extension", "Classified as a maternal breed type.");
            Add(catalog, "duroc", "pig", "Duroc", "United States",
                new[] { "terminal", "meat", "growth" }, PigTitle, PigUri,
                "Penn State Extension", "Classified as a terminal breed type.");
            Add(catalog, "pietrain", "pig", "Pietrain", "Belgium",
                new[] { "terminal", "meat", "carcass" }, PigTitle, PigUri,
                "Penn State Extension", "Classified as a terminal breed type.");

            Add(catalog, "pekin", "duck", "Pekin", "China",
                new[] { "meat", "dual-purpose" }, DuckTitle, DuckUri,
                "Cornell University College of Veterinary Medicine", "Common duck breed selected for rapid meat growth; commercial strains vary.");
            Add(catalog, "khaki-campbell", "duck", "Khaki Campbell", "United Kingdom",
                new[] { "egg", "layer" }, DuckTitle, DuckUri,
                "Cornell University College of Veterinary Medicine", "Common duck egg-type breed.");
            Add(catalog, "indian-runner", "duck", "Indian Runner", "Asia",
                new[] { "egg", "layer", "foraging" }, DuckTitle, DuckUri,
                "Cornell University College of Veterinary Medicine", "Common duck breed used for egg production.");
            Add(catalog, "muscovy", "duck", "Muscovy", "South America",
                new[] { "meat", "egg" }, DuckTitle, DuckUri,
                "Cornell University College of Veterinary Medicine", "Distinct species from common domestic ducks; different incubation and hybrid fertility biology.");
            Add(catalog, "alabio", "duck", "Alabio", "Indonesia (South Kalimantan)",
                new[] { "herding", "egg", "dual-purpose" }, DuckTitle, DuckUri,
                "Cornell University College of Veterinary Medicine", "Indonesian breed named among traditional herding ducks.");

            Add(catalog, "thoroughbred", "horse", "Thoroughbred", "United Kingdom",
                new[] { "racing", "flat-racing", "jumping" }, HorseTitle, HorseUri,
                "Penn State Extension", "Traditionally recognized as a racing and jumper breed; MSTN marker is separately scoped to Thoroughbreds.");
            Add(catalog, "quarter-horse", "horse", "American Quarter Horse", "United States",
                new[] { "speed", "agility", "working-cattle" }, HorseTitle, HorseUri,
                "Penn State Extension", "Recognized for speed, agility, and cattle-working aptitude.");

            return catalog;
        }

        private static void Add(LivestockBreedCatalog catalog, string id, string species,
            string name, string origin, string[] purposes, string sourceTitle, string sourceUri,
            string publisher, string notes)
        {
            catalog.Register(new LivestockBreedDefinition(id, species, name, origin,
                purposes, sourceTitle, sourceUri, publisher,
                BiologicalEvidenceGrade.GovernmentOrUniversity, notes));
        }
    }
}