namespace LivestockDynasty.Species
{
    /// <summary>Creates sourced starter profiles. Reference averages are research inputs, not universal breed constants.</summary>
    public static class DefaultSpeciesProfileCatalog
    {
        private const string NmsuTitle = "The Julian Date Calendar: A Helpful Tool for Livestock Management Decisions (Guide B-130)";
        private const string NmsuUri = "https://pubs.nmsu.edu/_b/B130/";
        private const string MsdTitle = "The Reproductive System in Animals — Approximate Gestation and Incubation Periods";
        private const string MsdUri = "https://www.msdvetmanual.com/reproductive-system/reproductive-system-introduction/the-reproductive-system-in-animals";

        public static SpeciesBiologyProfileRegistry CreateResearchRegistry()
        {
            var registry = new SpeciesBiologyProfileRegistry();
            string[] speciesCodes = { "cattle", "chicken", "goat", "sheep", "pig", "duck", "horse" };
            foreach (string code in speciesCodes)
                registry.Register(new SpeciesBiologyProfile(code, 1, "research"));
            return registry;
        }

        public static SpeciesBiologyProfileRegistry CreateReferenceSeededRegistry()
        {
            var registry = new SpeciesBiologyProfileRegistry();
            registry.Register(CreateProfile("cattle", 283, NmsuTitle, NmsuUri, "New Mexico State University Cooperative Extension", BiologicalEvidenceGrade.GovernmentOrUniversity, "Beef cattle reference average; breed and parity variation expected."));
            registry.Register(CreateProfile("goat", 150, NmsuTitle, NmsuUri, "New Mexico State University Cooperative Extension", BiologicalEvidenceGrade.GovernmentOrUniversity, "General goat reference average; breed and management variation expected."));
            registry.Register(CreateProfile("sheep", 150, NmsuTitle, NmsuUri, "New Mexico State University Cooperative Extension", BiologicalEvidenceGrade.GovernmentOrUniversity, "General sheep reference average; breed variation expected."));
            registry.Register(CreateProfile("pig", 114, NmsuTitle, NmsuUri, "New Mexico State University Cooperative Extension", BiologicalEvidenceGrade.GovernmentOrUniversity, "Swine reference average."));
            registry.Register(CreateProfile("horse", 340, NmsuTitle, NmsuUri, "New Mexico State University Cooperative Extension", BiologicalEvidenceGrade.GovernmentOrUniversity, "Horse reference average; mare and breed variation expected."));
            registry.Register(CreateProfile("chicken", 21, MsdTitle, MsdUri, "MSD Veterinary Manual; authored by Harry W. Momont, DVM, PhD, and reviewed by Joyce Carnevale, DVM, DABVP", BiologicalEvidenceGrade.IndustryReference, "Domestic chicken egg incubation reference."));
            var duck = CreateProfile("duck", 28, MsdTitle, MsdUri, "MSD Veterinary Manual; authored by Harry W. Momont, DVM, PhD, and reviewed by Joyce Carnevale, DVM, DABVP", BiologicalEvidenceGrade.IndustryReference, "Domestic duck reference; Muscovy is a separate incubation variant.");
            duck.AddParameter(new SpeciesBiologyParameter("muscovy_egg_incubation_days", 35, "day",
                MsdTitle, MsdUri,
                "MSD Veterinary Manual; authored by Harry W. Momont, DVM, PhD, and reviewed by Joyce Carnevale, DVM, DABVP",
                BiologicalEvidenceGrade.IndustryReference, "Muscovy duck (Cairina moschata)",
                "Species-specific incubation variant; do not apply to all domestic duck breeds."));
            registry.Register(duck);
            return registry;
        }

        private static SpeciesBiologyProfile CreateProfile(string speciesCode, double durationDays,
            string sourceTitle, string sourceUri, string publisher, BiologicalEvidenceGrade grade, string notes)
        {
            var profile = new SpeciesBiologyProfile(speciesCode, 1, "reference-seeded-needs-breed-validation");
            string parameterCode = speciesCode == "chicken" || speciesCode == "duck"
                ? "egg_incubation_days" : "gestation_duration_average_days";
            profile.AddParameter(new SpeciesBiologyParameter(parameterCode, durationDays, "day",
                sourceTitle, sourceUri, publisher, grade, "General reference average; not a universal breed constant.", notes));
            return profile;
        }
    }
}