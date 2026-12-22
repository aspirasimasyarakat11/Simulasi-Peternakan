namespace LivestockDynasty.Species
{
    /// <summary>Separates common domestic duck and Muscovy incubation references.</summary>
    public static class DuckBiologyProfileFactory
    {
        private const string SourceTitle = "The Reproductive System in Animals — Approximate Gestation and Incubation Periods";
        private const string SourceUri = "https://www.msdvetmanual.com/reproductive-system/reproductive-system-introduction/the-reproductive-system-in-animals";
        private const string Publisher = "MSD Veterinary Manual";

        public static SpeciesBiologyProfile Create()
        {
            var profile = new SpeciesBiologyProfile("duck", 1,
                "reference-seeded-domestic-duck-incubation-needs-breed-validation");
            Add(profile, "egg_incubation_days", 28, "day",
                "Domestic duck (common domestic duck); Muscovy is a separate variant.");
            Add(profile, "muscovy_egg_incubation_days", 35, "day",
                "Muscovy duck (Cairina moschata); do not apply to common domestic ducks.");
            return profile;
        }

        private static void Add(SpeciesBiologyProfile profile, string code, double value,
            string unit, string scope)
        {
            profile.AddParameter(new SpeciesBiologyParameter(code, value, unit,
                SourceTitle, SourceUri, Publisher, BiologicalEvidenceGrade.IndustryReference,
                scope, "Reference incubation duration; actual protocols depend on breed and incubator conditions."));
        }
    }
}