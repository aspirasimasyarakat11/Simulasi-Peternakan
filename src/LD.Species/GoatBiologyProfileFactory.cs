namespace LivestockDynasty.Species
{
    /// <summary>Evidence-seeded goat reproduction references; not breed-specific performance data.</summary>
    public static class GoatBiologyProfileFactory
    {
        private const string SourceTitle = "Goat Reproduction and Genetics";
        private const string SourceUri = "https://extension.psu.edu/animals-and-livestock/goats/reproduction-and-genetics";

        public static SpeciesBiologyProfile Create()
        {
            var profile = new SpeciesBiologyProfile("goat", 1,
                "reference-seeded-goat-gestation-needs-breed-and-system-validation");
            Add(profile, "gestation_duration_average_days", 150, "day", "Legacy average alias; breed and management variation expected. The sourced range is 148–152 days.");
            Add(profile, "gestation_min_days", 148, "day", "Goats; Penn State Extension reports 148–152 days.");
            Add(profile, "gestation_average_days", 150, "day", "Reference midpoint of reported 148–152 day range; not a breed constant.");
            Add(profile, "gestation_max_days", 152, "day", "Goats; Penn State Extension reports 148–152 days.");
            return profile;
        }

        private static void Add(SpeciesBiologyProfile profile, string code, double value,
            string unit, string notes)
        {
            profile.AddParameter(new SpeciesBiologyParameter(code, value, unit, SourceTitle,
                SourceUri, "Penn State Extension", BiologicalEvidenceGrade.GovernmentOrUniversity,
                "Goats; breed and production system not specified", notes));
        }
    }
}