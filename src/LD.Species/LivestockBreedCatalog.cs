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

            Add(catalog, "angus", "cattle", "Angus", null,
                new[] { "beef", "terminal", "carcass" }, CattleBeefTitle, CattleBeefUri,
                "Penn State Extension", "Common beef breed; detailed EPDs remain breed-association data.");
            Add(catalog, "simmental", "cattle", "Simmental", null,
                new[] { "beef", "maternal", "terminal" }, CattleBeefTitle, CattleBeefUri,
                "Penn State Extension", "Beef breed listed in extension guidance; role depends on line and selection.");
            Add(catalog, "charolais", "cattle", "Charolais", null,
                new[] { "beef", "terminal" }, CattleBeefTitle, CattleBeefUri,
                "Penn State Extension", "Beef breed listed in extension guidance.");
            Add(catalog, "holstein", "cattle", "Holstein", null,
                new[] { "dairy", "milk" }, CattleDairyTitle, CattleDairyUri,
                "Penn State Extension", "Major dairy breed; yield and body traits require line-specific data.");
            Add(catalog, "brahman", "cattle", "Brahman", null,
                new[] { "beef", "heat-adapted" }, "Beef cattle genetics",
                "https://extension.umn.edu/agriculture/animals-and-livestock/beef/beef-cattle-genetics",
                "University of Minnesota Extension", "Brahman-influenced cattle are noted for heat tolerance in crossbreeding examples.");
            Add(catalog, "bali", "cattle", "Bali", "Indonesia",
                new[] { "beef", "native-genetic-resource", "draught" }, "Sapi Bali",
                "https://repository.pertanian.go.id/items/ecdd3a50-783b-4618-b3c3-43e43b668bd0",
                "Loka Pengujian Standar Instrumen Ruminansia Besar, Kementerian Pertanian",
                "Domesticated from Indonesian banteng; official native Indonesian cattle genetic resource.");
            Add(catalog, "peranakan-ongole", "cattle", "Peranakan Ongole (PO)", "Indonesia",
                new[] { "beef", "local-adapted" }, "Pusat Genom Pertanian Indonesia — Genome of Livestock",
                "https://genom.brmp.pertanian.go.id/database/livestock",
                "Badan Riset dan Modernisasi Pertanian, Kementerian Pertanian",
                "Local beef cattle with documented coat and body phenotype; breed-specific quantitative data still needs validation.");
            Add(catalog, "madura", "cattle", "Madura", "Indonesia",
                new[] { "beef", "local-adapted" }, "Menyeleksi Bibit dan Bakalan Sapi Potong",
                "https://bbppkupang.bppsdmp.pertanian.go.id/storage/app/media/uploaded-files/Menyeleksi%20Bibit%20Sapi%20Potong.pdf",
                "Balai Besar Pelatihan Peternakan Kupang, Kementerian Pertanian",
                "Local Indonesian beef type; source describes brick-red coat and compact build.");

            Add(catalog, "white-leghorn", "chicken", "White Leghorn", null,
                new[] { "egg", "layer" }, ChickenLayerTitle, ChickenLayerUri,
                "University of Minnesota Extension", "Small-bodied commercial egg layer; exact strain performance varies.");
            Add(catalog, "cornish-cross", "chicken", "Cornish Cross", null,
                new[] { "meat", "broiler" }, ChickenMeatTitle, ChickenMeatUri,
                "University of Minnesota Extension", "Fast-growing commercial meat cross; not a true-breeding heritage breed.");
            catalog.Register(new LivestockBreedDefinition("ross-308", "chicken", "Ross 308 / 308 FF",
                null, new[] { "meat", "broiler", "commercial-broiler-line" },
                "ROSS 308/308 FF BROILER: Performance Objectives (2022)",
                "https://en.aviagen.com/assets/Tech_Center/Ross_Broiler/RossxRoss308-BroilerPerformanceObjectives2022-EN.pdf",
                "Aviagen", BiologicalEvidenceGrade.IndustryReference,
                "Commercial broiler genetic line with as-hatched daily performance objectives through day 56; published targets assume good management and recommended nutrient levels, and are not universal local-chicken expectations."));
            Add(catalog, "rhode-island-red", "chicken", "Rhode Island Red", null,
                new[] { "dual-purpose", "egg", "meat" }, PoultryGeneticsTitle, PoultryGeneticsUri,
                "Penn State Extension", "Extension identifies this breed as suitable for both meat and egg production.");
            Add(catalog, "australorp", "chicken", "Australorp", null,
                new[] { "egg", "layer" }, PoultryGeneticsTitle, PoultryGeneticsUri,
                "Penn State Extension", "Identified as a strong egg-producing breed.");
            Add(catalog, "plymouth-rock", "chicken", "Plymouth Rock", null,
                new[] { "dual-purpose", "egg", "meat" }, PoultryGeneticsTitle, PoultryGeneticsUri,
                "Penn State Extension", "Listed among dual-purpose and meat/egg breeds.");
            Add(catalog, "kub-1", "chicken", "Ayam KUB-1", "Indonesia (West Java)",
                new[] { "dual-purpose", "egg", "meat", "native-genetic-resource" },
                "Perbibitan Ayam Kampung Unggul Balitbangtan (KUB) Terstandar",
                "https://epublikasi.pertanian.go.id/index.php/pertanianpress/catalog/book/72",
                "Pertanian Press, Kementerian Pertanian",
                "Improved Indonesian village chicken line; reduced broodiness, useful for both egg and meat enterprises.");

            Add(catalog, "boer", "goat", "Boer", "South Africa",
                new[] { "meat", "growth", "carcass" }, "Meat Goat Production", "https://extension.psu.edu/meat-goat-production",
                "Penn State Extension", "Heavily muscled meat breed; coat pattern often white body/red head but varies.");
            Add(catalog, "kiko", "goat", "Kiko", "New Zealand",
                new[] { "meat", "survivability", "growth" }, "Meat Goat Production", "https://extension.psu.edu/meat-goat-production",
                "Penn State Extension", "Selected for survivability and growth; no single common coat pattern.");
            Add(catalog, "saanen", "goat", "Saanen", null,
                new[] { "dairy", "milk" }, GoatTitle, GoatUri,
                "Penn State Extension", "Recognized dairy goat breed.");
            Add(catalog, "angora", "goat", "Angora", "Türkiye",
                new[] { "fiber", "mohair" }, "Meat Goat Production", "https://extension.psu.edu/meat-goat-production",
                "Penn State Extension", "Primary purpose is mohair production.");
            Add(catalog, "peranakan-etawah", "goat", "Peranakan Etawah (PE)", "Indonesia",
                new[] { "dual-purpose", "dairy", "meat", "local-genetic-resource" },
                "Mengenal Bibit Kambing Peranakan Etawah (PE) sesuai SNI 7352-1:2015",
                "https://babel.brmp.pertanian.go.id/index.php/berita/mengenal-bibit-kambing-peranakan-etawah-pe-sesuai-sni-7352-1-2015",
                "Balai Perakitan dan Pengujian Pertanian, Kementerian Pertanian",
                "Indonesian composite of Kacang and Etawah; source documents long pendulous ears and convex facial profile.");

            catalog.Register(new LivestockBreedDefinition("sapera", "goat",
                "Sapera (Saanen sire × PE dam)", "Indonesia",
                new[] { "dairy", "milk", "crossbred-line", "tropical-adapted" },
                "Association of CSN1S1 gene polymorphism on milk components of the Indonesian local PE cross-dairy goats",
                "https://pmc.ncbi.nlm.nih.gov/articles/PMC12186797/",
                "Anggraini et al. (2025), Journal of Advanced Veterinary and Animal Research; IPB University and Research Center for Animal Husbandry, BRIN",
                BiologicalEvidenceGrade.PeerReviewed,
                "Experimental dairy cross: Saanen sire × Peranakan Etawah dam; study population was 50% Saanen and 50% PE, not a claim that every Sapera line has identical production."));

            Add(catalog, "boerka", "goat", "Boerka", "Indonesia",
                new[] { "meat", "growth", "tropical-adapted" },
                "Kenali Ragam Kambing dan Domba",
                "https://pustaka.bppsdmp.pertanian.go.id/info-literasi/info-literasi-kenali-ragam-kambing-dan-domba",
                "Pusat Perpustakaan dan Literasi Pertanian, Kementerian Pertanian",
                "Cross of Kacang and Boer developed for higher body weight and adaptation to humid tropical conditions.");

            Add(catalog, "suffolk", "sheep", "Suffolk", null,
                new[] { "meat", "terminal", "growth" }, SheepTitle, SheepUri,
                "Penn State Extension", "Known for lamb conformation and growth.");
            Add(catalog, "merino", "sheep", "Merino", null,
                new[] { "wool", "fine-fiber" }, SheepTitle, SheepUri,
                "Penn State Extension", "Produces fine-quality wool.");
            Add(catalog, "dorper", "sheep", "Dorper", null,
                new[] { "meat", "hair-sheep" }, "So You Want to Raise Sheep or Goats?",
                "https://extension.psu.edu/so-you-want-to-raise-sheep-or-goats",
                "Penn State Extension", "Hair sheep breed used primarily for meat.");
            Add(catalog, "east-friesian", "sheep", "East Friesian", null,
                new[] { "dairy", "milk" }, SheepTitle, SheepUri,
                "Penn State Extension", "Recognized dairy sheep breed with high milk yield.");
            Add(catalog, "garut", "sheep", "Garut / Priangan", "Indonesia (West Java)",
                new[] { "meat", "local-genetic-resource", "show" },
                "Memahami Bangsa Domba Asli Indonesia",
                "https://bbppkupang.bppsdmp.pertanian.go.id/blog/memahami-bangsa-domba-asli-indonesia",
                "Balai Besar Pelatihan Peternakan Kupang, Kementerian Pertanian",
                "Local composite breed; rams are horned with spiral horns, ewes are generally polled.");
            Add(catalog, "fat-tailed-indonesian", "sheep", "Domba Ekor Gemuk", "Indonesia (Eastern regions)",
                new[] { "meat", "local-genetic-resource" },
                "Petunjuk Teknis Manajemen Pemeliharaan Ternak Domba",
                "https://repository.pertanian.go.id/server/api/core/bitstreams/e0f2b475-80ef-41d0-93fa-e022f93ae60f/content",
                "Balai Pengkajian Teknologi Pertanian Jawa Barat, Kementerian Pertanian",
                "Regional Indonesian sheep type characterized by a fat tail.");
            Add(catalog, "batur", "sheep", "Batur", "Indonesia (Central Java)",
                new[] { "meat", "wool", "local-genetic-resource" },
                "Kenali Ragam Kambing dan Domba",
                "https://pustaka.bppsdmp.pertanian.go.id/info-literasi/info-literasi-kenali-ragam-kambing-dan-domba",
                "Pusat Perpustakaan dan Literasi Pertanian, Kementerian Pertanian",
                "Local Batur sheep described as a Merino and thin-tail sheep cross; meat and wool use.");

            Add(catalog, "landrace", "pig", "Landrace", null,
                new[] { "maternal", "reproduction" }, PigTitle, PigUri,
                "Penn State Extension", "Classified as a maternal breed type.");
            Add(catalog, "yorkshire", "pig", "Yorkshire", null,
                new[] { "maternal", "reproduction" }, PigTitle, PigUri,
                "Penn State Extension", "Classified as a maternal breed type.");
            Add(catalog, "duroc", "pig", "Duroc", null,
                new[] { "terminal", "meat", "growth" }, PigTitle, PigUri,
                "Penn State Extension", "Classified as a terminal breed type.");
            Add(catalog, "pietrain", "pig", "Pietrain", null,
                new[] { "terminal", "meat", "carcass" }, PigTitle, PigUri,
                "Penn State Extension", "Classified as a terminal breed type.");
            Add(catalog, "bali-local", "pig", "Babi Bali", "Indonesia (Bali)",
                new[] { "meat", "local-genetic-resource" },
                "Petunjuk Teknis Pengumpulan dan Penyajian Data Peternakan dan Kesehatan Hewan",
                "https://ditjenpkh.pertanian.go.id/storage/photos/shares/konten/publikasi/files/Juknis%20Data%20Pokok%20PKH%20Baru.pdf",
                "Direktorat Jenderal Peternakan dan Kesehatan Hewan, Kementerian Pertanian",
                "Recognized Indonesian local pig population.");
            Add(catalog, "nias-local", "pig", "Babi Nias", "Indonesia (Nias)",
                new[] { "meat", "local-genetic-resource" },
                "Petunjuk Teknis Pengumpulan dan Penyajian Data Peternakan dan Kesehatan Hewan",
                "https://jdih.pertanian.go.id/jdih-ops/download/ab9JViMhcpAIBv9zLY2yJ85cSPMKN2gbzBlntlXW.pdf",
                "Kementerian Pertanian", "Recognized Indonesian local pig population.");
            Add(catalog, "toba-local", "pig", "Babi Toba", "Indonesia (North Sumatra)",
                new[] { "meat", "local-genetic-resource" },
                "Peraturan Menteri Pertanian Nomor 34 Tahun 2025 — Pembibitan dan Budi Daya Babi",
                "https://jdih.pertanian.go.id/jdih-ops/download/ab9JViMhcpAIBv9zLY2yJ85cSPMKN2gbzBlntlXW.pdf",
                "Kementerian Pertanian", "Recognized Indonesian local pig population.");
            Add(catalog, "toraja-local", "pig", "Babi Toraja", "Indonesia (South Sulawesi)",
                new[] { "meat", "local-genetic-resource" },
                "Peraturan Menteri Pertanian Nomor 34 Tahun 2025 — Pembibitan dan Budi Daya Babi",
                "https://jdih.pertanian.go.id/jdih-ops/download/ab9JViMhcpAIBv9zLY2yJ85cSPMKN2gbzBlntlXW.pdf",
                "Kementerian Pertanian", "Recognized Indonesian local pig population.");
            Add(catalog, "timor-local", "pig", "Babi Timor", "Indonesia (Timor)",
                new[] { "meat", "local-genetic-resource" },
                "Peraturan Menteri Pertanian Nomor 34 Tahun 2025 — Pembibitan dan Budi Daya Babi",
                "https://jdih.pertanian.go.id/jdih-ops/download/ab9JViMhcpAIBv9zLY2yJ85cSPMKN2gbzBlntlXW.pdf",
                "Kementerian Pertanian", "Recognized Indonesian local pig population.");

            Add(catalog, "pekin", "duck", "Pekin", "China",
                new[] { "meat", "dual-purpose" }, DuckTitle, DuckUri,
                "Cornell University College of Veterinary Medicine", "Common duck breed selected for rapid meat growth; commercial strains vary.");
            Add(catalog, "khaki-campbell", "duck", "Khaki Campbell", null,
                new[] { "egg", "layer" }, DuckTitle, DuckUri,
                "Cornell University College of Veterinary Medicine", "Common duck egg-type breed.");
            Add(catalog, "indian-runner", "duck", "Indian Runner", null,
                new[] { "egg", "layer", "foraging" }, DuckTitle, DuckUri,
                "Cornell University College of Veterinary Medicine", "Common duck breed used for egg production.");
            Add(catalog, "muscovy", "duck", "Muscovy", "South America",
                new[] { "meat", "egg" }, DuckTitle, DuckUri,
                "Cornell University College of Veterinary Medicine", "Distinct species from common domestic ducks; different incubation and hybrid fertility biology.");
            Add(catalog, "alabio", "duck", "Alabio", "Indonesia",
                new[] { "herding", "egg", "dual-purpose" }, DuckTitle, DuckUri,
                "Cornell University College of Veterinary Medicine", "Indonesian breed named among traditional herding ducks.");
            Add(catalog, "mojosari", "duck", "Mojosari", "Indonesia (East Java)",
                new[] { "egg", "layer", "local-genetic-resource" },
                "Itik Mojosari",
                "https://bptuhptpelaihari.ditjenpkh.pertanian.go.id/foto/itik-mojosari",
                "Balai Pembibitan Ternak Unggul dan Hijauan Pakan Ternak Pelaihari, Kementerian Pertanian",
                "Local egg-type duck originating from Modopuro, Mojosari, Mojokerto.");
            Add(catalog, "tegal", "duck", "Tegal", "Indonesia (Central Java)",
                new[] { "egg", "layer", "local-genetic-resource" },
                "Budi Daya Ternak Itik",
                "https://repository.pertanian.go.id/bitstreams/64503e11-2f06-4a80-97d7-bef4349140ff/download",
                "Pusat Perpustakaan Pertanian, Kementerian Pertanian",
                "Recognized Indonesian local duck type; often raised for egg production.");
            Add(catalog, "magelang", "duck", "Magelang", "Indonesia (Central Java)",
                new[] { "egg", "layer", "local-genetic-resource" },
                "Itik Magelang and local duck production guidance",
                "https://bbppkupang.bppsdmp.pertanian.go.id/index.php/blog/jenis-itik-yang-cocok-diternakkan-di-kandang-baterai",
                "Balai Besar Pelatihan Peternakan Kupang, Kementerian Pertanian",
                "Distinctive white neck-ring feather marking is described in extension guidance.");
            Add(catalog, "bali-local-duck", "duck", "Bali", "Indonesia (Bali)",
                new[] { "egg", "local-genetic-resource" },
                "Budi Daya Ternak Itik",
                "https://repository.pertanian.go.id/bitstreams/64503e11-2f06-4a80-97d7-bef4349140ff/download",
                "Pusat Perpustakaan Pertanian, Kementerian Pertanian",
                "Regional Indonesian local duck type.");

            catalog.Register(new LivestockBreedDefinition("alabio-mojosari-am", "duck",
                "Alabio × Mojosari (AM cross)", "Indonesia",
                new[] { "egg", "crossbred-line", "local-genetic-resource" },
                "Reciprocal crosses between Alabio and Mojosari ducks: early egg production",
                "https://download.garuda.kemdikbud.go.id/article.php?article=1193067&title=Reciprocal+crosses+between+Alabio+and+Mojosari+ducks++early+egg+production&val=7168",
                "Prasetyo & Susanti, Balai Penelitian Ternak; Jurnal Ilmu Ternak dan Veteriner 5(4), 2000",
                BiologicalEvidenceGrade.PeerReviewed,
                "Research genotype AM: Alabio sire × Mojosari dam. Experimental directional cross: Alabio sire × Mojosari dam; not a claim of a standardized registered breed."));
            catalog.Register(new LivestockBreedDefinition("mojosari-alabio-ma", "duck",
                "Mojosari × Alabio (MA cross)", "Indonesia",
                new[] { "egg", "crossbred-line", "local-genetic-resource" },
                "Reciprocal crosses between Alabio and Mojosari ducks: early egg production",
                "https://download.garuda.kemdikbud.go.id/article.php?article=1193067&title=Reciprocal+crosses+between+Alabio+and+Mojosari+ducks++early+egg+production&val=7168",
                "Prasetyo & Susanti, Balai Penelitian Ternak; Jurnal Ilmu Ternak dan Veteriner 5(4), 2000",
                BiologicalEvidenceGrade.PeerReviewed,
                "Research genotype MA: Mojosari sire × Alabio dam. Experimental directional cross: Mojosari sire × Alabio dam; not a claim of a standardized registered breed."));

            Add(catalog, "thoroughbred", "horse", "Thoroughbred", null,
                new[] { "racing", "flat-racing", "jumping" }, HorseTitle, HorseUri,
                "Penn State Extension", "Traditionally recognized as a racing and jumper breed; MSTN marker is separately scoped to Thoroughbreds.");
            Add(catalog, "quarter-horse", "horse", "American Quarter Horse", null,
                new[] { "speed", "agility", "working-cattle" }, HorseTitle, HorseUri,
                "Penn State Extension", "Recognized for speed, agility, and cattle-working aptitude.");
            Add(catalog, "sumbawa", "horse", "Kuda Sumbawa", "Indonesia (West Nusa Tenggara)",
                new[] { "local-genetic-resource", "riding", "work" },
                "Penetapan Rumpun atau Galur Ternak",
                "https://ditjenpkh.pertanian.go.id/artikel/penetapan-rumpun-atau-galur-ternak",
                "Direktorat Jenderal Peternakan dan Kesehatan Hewan, Kementerian Pertanian",
                "Officially recognized Indonesian local horse population.");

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