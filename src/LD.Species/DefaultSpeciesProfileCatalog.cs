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
            registry.Register(CattleBeefBiologyProfileFactory.Create());
            registry.Register(ChickenBiologyProfileFactory.Create());
            registry.Register(GoatBiologyProfileFactory.Create());
            registry.Register(SheepBiologyProfileFactory.Create());
            registry.Register(PigBiologyProfileFactory.Create());
            registry.Register(DuckBiologyProfileFactory.Create());
            registry.Register(HorseBiologyProfileFactory.Create());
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