namespace LivestockDynasty.Species
{
    /// <summary>Evidence-seeded goat reproduction references; not breed-specific performance data.</summary>
    public static class GoatBiologyProfileFactory
    {
        private const string SourceTitle = "Goat Reproduction and Genetics";
        private const string SourceUri = "https://extension.psu.edu/animals-and-livestock/goats/reproduction-and-genetics";

        public static SpeciesBiologyProfile Create()
        {
            var profile = new SpeciesBiologyProfile("goat", 2,
                "reference-seeded-goat-gestation-needs-breed-and-system-validation");
            Add(profile, "gestation_duration_average_days", 150, "day", "Legacy average alias; breed and management variation expected. The sourced range is 148–152 days.");
            Add(profile, "gestation_min_days", 148, "day", "Goats; Penn State Extension reports 148–152 days.");
            Add(profile, "gestation_average_days", 150, "day", "Reference midpoint of reported 148–152 day range; not a breed constant.");
            Add(profile, "gestation_max_days", 152, "day", "Goats; Penn State Extension reports 148–152 days.");
            AddConditionReferences(profile);
            return profile;
        }

        private static void AddConditionReferences(SpeciesBiologyProfile profile)
        {
            AddCondition(profile, "small_ruminant_bcs_min_score", 1, "Goats", "Lower bound of the 1–5 hands-on body-condition scale.");
            AddCondition(profile, "small_ruminant_bcs_max_score", 5, "Goats", "Upper bound of the 1–5 hands-on body-condition scale.");
            AddCondition(profile, "bcs_female_pre_breeding_min_score", 2.5, "Goats", "Lower end of the 2.5–3.5 target for does before breeding.");
            AddCondition(profile, "bcs_female_pre_breeding_max_score", 3.5, "Goats", "Upper end of the 2.5–3.5 target for does before breeding.");
            AddCondition(profile, "bcs_female_pre_parturition_min_score", 3.0, "Goats", "Lower end of the 3.0–3.5 target for does before birth.");
            AddCondition(profile, "bcs_female_pre_parturition_max_score", 3.5, "Goats", "Upper end of the 3.0–3.5 target for does before birth.");
            AddCondition(profile, "bcs_male_pre_breeding_min_score", 3.0, "Goats", "Lower end of the 3.0–3.5 target for bucks before breeding.");
            AddCondition(profile, "bcs_male_pre_breeding_max_score", 3.5, "Goats", "Upper end of the 3.0–3.5 target for bucks before breeding.");
        }

        private static void AddCondition(SpeciesBiologyProfile profile, string code, double value, string scope, string notes)
        {
            profile.AddParameter(new SpeciesBiologyParameter(code, value, "score",
                "Body Condition Scoring Goats & Sheep", "https://www.wildcatdistrict.k-state.edu/featured-topics/livestock-forage/news-articles/6.29.23%20ASBody%20Condition%20Scoring%20Goats%20and%20Sheep.pdf",
                "Kansas State University Research and Extension", BiologicalEvidenceGrade.GovernmentOrUniversity,
                scope + "; 1–5 scale with half-point increments", notes));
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