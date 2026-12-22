using System;
using System.Collections.Generic;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Source-backed appearance descriptors for procedural rendering and artist reference.
    /// Missing fields are intentionally left blank; these are not finished meshes or rigs.
    /// </summary>
    public sealed class BreedVisualProfile
    {
        public string BreedId { get; }
        public string SpeciesCode { get; }
        public string CoatDescription { get; }
        public string PatternDescription { get; }
        public string BodyTypeDescription { get; }
        public string DistinctiveFeatures { get; }
        public string SexualDimorphism { get; }
        public string SourceTitle { get; }
        public string SourceUri { get; }
        public string SourcePublisher { get; }
        public BiologicalEvidenceGrade EvidenceGrade { get; }

        public BreedVisualProfile(string breedId, string speciesCode, string coatDescription,
            string patternDescription, string bodyTypeDescription, string distinctiveFeatures,
            string sexualDimorphism, string sourceTitle, string sourceUri, string sourcePublisher,
            BiologicalEvidenceGrade evidenceGrade)
        {
            if (string.IsNullOrWhiteSpace(breedId)) throw new ArgumentException("Breed ID is required.", nameof(breedId));
            if (!SpeciesCodeRules.IsPlayable(speciesCode)) throw new ArgumentException("Playable species code is required.", nameof(speciesCode));
            if (string.IsNullOrWhiteSpace(sourceTitle) || string.IsNullOrWhiteSpace(sourcePublisher))
                throw new ArgumentException("Visual reference provenance is required.");
            if (!Uri.TryCreate(sourceUri, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("A valid HTTP(S) source URI is required.", nameof(sourceUri));
            if (string.IsNullOrWhiteSpace(coatDescription) &&
                string.IsNullOrWhiteSpace(patternDescription) &&
                string.IsNullOrWhiteSpace(bodyTypeDescription) &&
                string.IsNullOrWhiteSpace(distinctiveFeatures) &&
                string.IsNullOrWhiteSpace(sexualDimorphism))
                throw new ArgumentException("At least one visual descriptor is required.");
            if (!Enum.IsDefined(typeof(BiologicalEvidenceGrade), evidenceGrade))
                throw new ArgumentOutOfRangeException(nameof(evidenceGrade));

            BreedId = breedId.Trim();
            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            CoatDescription = Normalize(coatDescription);
            PatternDescription = Normalize(patternDescription);
            BodyTypeDescription = Normalize(bodyTypeDescription);
            DistinctiveFeatures = Normalize(distinctiveFeatures);
            SexualDimorphism = Normalize(sexualDimorphism);
            SourceTitle = sourceTitle.Trim();
            SourceUri = uri.AbsoluteUri;
            SourcePublisher = sourcePublisher.Trim();
            EvidenceGrade = evidenceGrade;
        }

        private static string Normalize(string value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public sealed class BreedVisualCatalog
    {
        private readonly Dictionary<string, BreedVisualProfile> _profiles =
            new Dictionary<string, BreedVisualProfile>(StringComparer.OrdinalIgnoreCase);

        public int Count => _profiles.Count;

        public void Register(BreedVisualProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            string key = profile.SpeciesCode + ":" + profile.BreedId;
            if (_profiles.ContainsKey(key)) throw new InvalidOperationException("Visual profile already exists.");
            _profiles.Add(key, profile);
        }

        public bool TryGet(string speciesCode, string breedId, out BreedVisualProfile profile)
        {
            if (string.IsNullOrWhiteSpace(speciesCode) || string.IsNullOrWhiteSpace(breedId))
            {
                profile = null;
                return false;
            }
            return _profiles.TryGetValue(speciesCode.Trim() + ":" + breedId.Trim(), out profile);
        }
    }

    public static class DefaultBreedVisualCatalog
    {
        public static BreedVisualCatalog Create()
        {
            var catalog = new BreedVisualCatalog();
            Add(catalog, "bali", "cattle", "Short, smooth coat.", "Females and young males reddish-brown; mature intact males darken toward black. White lower legs and rump patch; dark dorsal line.",
                "Compact beef-type body; no pronounced hump.", "Black tail tip; horns and sex-specific coat change.",
                "Mature bulls become darker than cows.", "Sapi Bali — qualitative and quantitative seedstock characteristics",
                "https://babel.brmp.pertanian.go.id/berita/standar-dalam-memilih-sapi-bakalan-untuk-penggemukan-yang-optimal",
                "Balai Perakitan dan Pengujian Pertanian, Kementerian Pertanian");
            Add(catalog, "peranakan-ongole", "cattle", "White to grey coat.", "Dark skin around the eyes.",
                "Large hump, long legs, prominent dewlap.", "Large bright eyes and loose skin folds from neck to belly.",
                null, "Pusat Genom Pertanian Indonesia — Genome of Livestock",
                "https://genom.brmp.pertanian.go.id/database/livestock", "Badan Riset dan Modernisasi Pertanian, Kementerian Pertanian");
            Add(catalog, "madura", "cattle", "Brick-red coat.", "Relatively uniform red coloration.",
                "Compact body with broad frame and short legs.", "A hump distinguishes it from Bali cattle.",
                null, "Menyeleksi Bibit dan Bakalan Sapi Potong",
                "https://bbppkupang.bppsdmp.pertanian.go.id/storage/app/media/uploaded-files/Menyeleksi%20Bibit%20Sapi%20Potong.pdf",
                "Balai Besar Pelatihan Peternakan Kupang, Kementerian Pertanian");

            Add(catalog, "kub-1", "chicken", "Feather colour varies like Indonesian village chickens.",
                "Multiple natural colour and pattern variants.", "Village-chicken body type; strain-level body shape data remains to be validated.",
                "Comb and feather form vary within the population.", null,
                "Budidaya Ayam KUB (Ayam Kampung Unggul Balitbangtan)",
                "https://repository.pertanian.go.id/items/4dc68f66-b67a-49cb-b9e9-35051967e8a1",
                "Balai Pengkajian Teknologi Pertanian Riau, Kementerian Pertanian");

            Add(catalog, "peranakan-etawah", "goat", "Long hair on neck, shoulders, back, and thighs.",
                "Coat length is especially prominent on neck and hindquarters.", "Tall, narrow-bodied dairy/dual-purpose type.",
                "Long pendulous ears with folded tips; convex facial profile; beard; slightly curved horn tips.",
                "Sex-specific size and horn expression require further breed-standard mapping.",
                "Mengenal Bibit Kambing Peranakan Etawah (PE) sesuai SNI 7352-1:2015",
                "https://babel.brmp.pertanian.go.id/index.php/berita/mengenal-bibit-kambing-peranakan-etawah-pe-sesuai-sni-7352-1-2015",
                "Balai Perakitan dan Pengujian Pertanian, Kementerian Pertanian");
            Add(catalog, "boer", "goat", "White body with red head is a common pattern, but coat patterns vary.",
                "White body/red head common; not a fixed phenotype.", "Heavily muscled meat-goat frame.",
                "Broad muscular body; individual horn and ear variation should be retained.",
                null, "Meat Goat Production", "https://extension.psu.edu/meat-goat-production", "Penn State Extension");
            Add(catalog, "angora", "goat", "Long, lustrous mohair locks over most of the body.",
                "Open face with long locks on body.", "Fiber-type goat with fleece-like mohair coat.",
                "Both sexes are horned in the described breed type.", null,
                "Meat Goat Production", "https://extension.psu.edu/meat-goat-production", "Penn State Extension");

            Add(catalog, "garut", "sheep", "Longer fleece; colour varies white, black, brown, or mixed.",
                "White, black, brown, and mixed coat colours.", "Large, broad-bodied local sheep.",
                "Rams have large spiral horns; ewes are generally polled.",
                "Marked sexual dimorphism in horn development.",
                "Memahami Bangsa Domba Asli Indonesia",
                "https://bbppkupang.bppsdmp.pertanian.go.id/blog/memahami-bangsa-domba-asli-indonesia",
                "Balai Besar Pelatihan Peternakan Kupang, Kementerian Pertanian");
            Add(catalog, "fat-tailed-indonesian", "sheep", "Dense fleece, often cream to brownish.",
                "Distinct enlarged fat tail with narrow tip.", "Larger frame than thin-tailed local sheep.",
                "Fat deposits accumulate at the tail base.",
                "Rams may be horned while ewes are generally polled.",
                "Petunjuk Teknis Manajemen Pemeliharaan Ternak Domba",
                "https://repository.pertanian.go.id/server/api/core/bitstreams/e0f2b475-80ef-41d0-93fa-e022f93ae60f/content",
                "Balai Pengkajian Teknologi Pertanian Jawa Barat, Kementerian Pertanian");

            Add(catalog, "timor-local", "pig", "Black is common, with black-white and brick-red variants.",
                "Solid or mixed black, white, and brick-red markings.", "Medium body with relatively small head.",
                "Back may be relatively weak in some local populations; keep body condition and pregnancy variation visible.",
                null, "Karakteristik dan pelestarian babi lokal Indonesia",
                "https://repository.pertanian.go.id/server/api/core/bitstreams/2be2eb1d-8729-4878-8159-1d7103944e59/content",
                "Repository Kementerian Pertanian");
            Add(catalog, "bali-local", "pig", "Black coat with coarse hair.",
                "Regional Bali populations may vary; some have white markings on four legs.", "Large, low-set body with arched back and relatively short snout.",
                "Erect pointed ears; short snout; coarse hair. Regional differences should be preserved.",
                null, "Karakteristik babi lokal Indonesia",
                "https://repository.pertanian.go.id/server/api/core/bitstreams/32ede9be-5e06-45b9-abcd-b132dfdf6fc9/content",
                "BPTP Balitbangtan Papua, Kementerian Pertanian");
            Add(catalog, "toraja-local", "pig", "Black to dark-black coat; coarse hair.",
                "Generally dark coat.", "Medium-sized body with curved back.",
                "Small head and slightly pointed ears.",
                null, "Karakteristik dan pelestarian babi lokal Indonesia",
                "https://repository.pertanian.go.id/server/api/core/bitstreams/2be2eb1d-8729-4878-8159-1d7103944e59/content",
                "Repository Kementerian Pertanian");

            Add(catalog, "pekin", "duck", "White plumage; yellow skin and bill.",
                "Predominantly white.", "Heavy meat-type duck with broad body.",
                "Orange-yellow bill and feet.", null, "Domestic Ducks",
                "https://www.vet.cornell.edu/animal-health-diagnostic-center/programs/duck-research-laboratory/domestic-ducks",
                "Cornell University College of Veterinary Medicine");
            Add(catalog, "muscovy", "duck", "White or coloured feather varieties.",
                "White and coloured varieties occur.", "Large body; males are substantially larger than females.",
                "Distinct fleshy caruncles on head and face.", "Strong male-female size difference.",
                "Domestic Ducks",
                "https://www.vet.cornell.edu/animal-health-diagnostic-center/programs/duck-research-laboratory/domestic-ducks",
                "Cornell University College of Veterinary Medicine");
            Add(catalog, "magelang", "duck", "White feather band around the neck.",
                "Distinctive narrow white neck-ring, about 1–2 cm wide.", "Local laying duck type.",
                "White neck-ring is a key identifying visual feature.", null,
                "Jenis Itik yang Cocok Diternakkan di Kandang Baterai",
                "https://bbppkupang.bppsdmp.pertanian.go.id/index.php/blog/jenis-itik-yang-cocok-diternakkan-di-kandang-baterai",
                "Balai Besar Pelatihan Peternakan Kupang, Kementerian Pertanian");
            Add(catalog, "mojosari", "duck", "Reddish plumage with brown, black, and white variations.",
                "Reddish-brown colour variants; drakes may show curled tail feathers.",
                "Upright, relatively slender body.", "Tall stance and reddish plumage.",
                "Male curled tail feathers may be present.",
                "Galur Itik Unggul: Rahasia Telur Melimpah dan Daging Berkualitas",
                "https://pustaka.bppsdmp.pertanian.go.id/info-literasi/galur-itik-unggul-rahasia-telur-melimpah-daging-berkualitas",
                "Pusat Perpustakaan dan Literasi Pertanian, Kementerian Pertanian");
            Add(catalog, "thoroughbred", "horse", "Coat colour is not constrained by this reference.",
                "Individual Thoroughbreds can have multiple coat colours; a breed-specific colour frequency model is not yet sourced.",
                "Reference sample mean: height 65 in, body length 68 in, girth 76 in, neck 38 in, weight 1,184 lb. These are study sample means, not breed standards.",
                "Conformation must be assessed individually; balanced proportions, shoulder/limb angles, and hindquarter muscling influence athletic function.",
                null, "Estimating actual and ideal bodyweight of adult horses",
                "https://extension.umn.edu/agriculture/animals-and-livestock/horse/estimating-horse-bodyweight",
                "University of Minnesota Extension");
            Add(catalog, "sumbawa", "horse", "Body colour ranges from light to dark.",
                "Coat colour ranges from light to dark; avoid a single fixed colour.", "Compact, relatively small body; flat back, with a slightly concave back in the racing type.",
                "Relatively large nose and mouth; long, dense tail hair; small hooves; hind legs sit higher.",
                null, "Keputusan Menteri Pertanian Nomor 2917/Kpts/OT.140/6/2011 — Penetapan Rumpun Kuda Sumbawa",
                "https://repository.pertanian.go.id/server/api/core/bitstreams/09db27f2-dc5c-46c5-8330-6b0927813278/content",
                "Kementerian Pertanian");

            return catalog;
        }

        private static void Add(BreedVisualCatalog catalog, string breedId, string speciesCode,
            string coat, string pattern, string body, string features, string dimorphism,
            string sourceTitle, string sourceUri, string publisher)
        {
            catalog.Register(new BreedVisualProfile(breedId, speciesCode, coat, pattern,
                body, features, dimorphism, sourceTitle, sourceUri, publisher,
                BiologicalEvidenceGrade.GovernmentOrUniversity));
        }
    }
}