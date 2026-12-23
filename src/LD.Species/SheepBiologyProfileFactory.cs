namespace LivestockDynasty.Species
{
    /// <summary>Separate meat- and wool-sheep gestation ranges; no universal sheep duration.</summary>
    public static class SheepBiologyProfileFactory
    {
        private const string SourceTitle = "So You Want to Raise Sheep or Goats?";
        private const string SourceUri = "https://extension.psu.edu/so-you-want-to-raise-sheep-or-goats";

        public static SpeciesBiologyProfile Create()
        {
            var profile = new SpeciesBiologyProfile("sheep", 2,
                "reference-seeded-sheep-production-type-gestation-needs-breed-validation");
            Add(profile, "gestation_duration_average_days", 150, "day", "Legacy general average alias; production-type-specific ranges are separately represented.");
            Add(profile, "meat_sheep_gestation_min_days", 144, "day",
                "Meat sheep breeds; Penn State Extension range 144–147 days.");
            Add(profile, "meat_sheep_gestation_max_days", 147, "day",
                "Meat sheep breeds; Penn State Extension range 144–147 days.");
            Add(profile, "wool_sheep_gestation_min_days", 148, "day",
                "Wool sheep breeds; Penn State Extension range 148–151 days.");
            Add(profile, "wool_sheep_gestation_max_days", 151, "day",
                "Wool sheep breeds; Penn State Extension range 148–151 days.");
            AddConditionReferences(profile);
            return profile;
        }

        private static void AddConditionReferences(SpeciesBiologyProfile profile)
        {
            AddCondition(profile, "small_ruminant_bcs_min_score", 1, "Sheep", "Lower bound of the 1–5 hands-on body-condition scale.");
            AddCondition(profile, "small_ruminant_bcs_max_score", 5, "Sheep", "Upper bound of the 1–5 hands-on body-condition scale.");
            AddCondition(profile, "bcs_female_pre_breeding_min_score", 2.5, "Sheep", "Lower end of the 2.5–3.5 target for ewes before breeding.");
            AddCondition(profile, "bcs_female_pre_breeding_max_score", 3.5, "Sheep", "Upper end of the 2.5–3.5 target for ewes before breeding.");
            AddCondition(profile, "bcs_female_pre_parturition_min_score", 3.0, "Sheep", "Lower end of the 3.0–3.5 target for ewes before birth.");
            AddCondition(profile, "bcs_female_pre_parturition_max_score", 3.5, "Sheep", "Upper end of the 3.0–3.5 target for ewes before birth.");
            AddCondition(profile, "bcs_male_pre_breeding_min_score", 3.0, "Sheep", "Lower end of the 3.0–3.5 target for rams before breeding.");
            AddCondition(profile, "bcs_male_pre_breeding_max_score", 3.5, "Sheep", "Upper end of the 3.0–3.5 target for rams before breeding.");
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
                "Sheep production type; individual breed validation required", notes));
        }
    }
}