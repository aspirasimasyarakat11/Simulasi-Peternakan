namespace LivestockDynasty.Species
{
    /// <summary>Starter equine biology references; not a complete breed or racing-performance model.</summary>
    public static class HorseBiologyProfileFactory
    {
        public static SpeciesBiologyProfile Create()
        {
            var profile = new SpeciesBiologyProfile("horse", 2,
                "reference-seeded-equine-needs-breed-discipline-and-climate-validation");
            profile.AddParameter(new SpeciesBiologyParameter(
                "gestation_duration_average_days", 340, "day",
                "The Julian Date Calendar: A Helpful Tool for Livestock Management Decisions (Guide B-130)",
                "https://pubs.nmsu.edu/_b/B130/",
                "New Mexico State University Cooperative Extension",
                BiologicalEvidenceGrade.GovernmentOrUniversity,
                "Domestic horse; general reference average",
                "Backward-compatible general gestation average alias."));
            profile.AddParameter(new SpeciesBiologyParameter(
                "gestation_average_days", 340, "day",
                "The Julian Date Calendar: A Helpful Tool for Livestock Management Decisions (Guide B-130)",
                "https://pubs.nmsu.edu/_b/B130/",
                "New Mexico State University Cooperative Extension",
                BiologicalEvidenceGrade.GovernmentOrUniversity,
                "Domestic horse; general reference average",
                "Approximate average only; mare, breed, season, and individual variation occur."));
            profile.AddParameter(new SpeciesBiologyParameter(
                "forage_minimum_percent_of_ration", 50, "percent",
                "Using hay in horse diets",
                "https://extension.umn.edu/agriculture/animals-and-livestock/horse/hay-in-horse-diets",
                "University of Minnesota Extension",
                BiologicalEvidenceGrade.GovernmentOrUniversity,
                "Most classes of horses",
                "Forage should make up at least half of the daily ration; nutrient needs vary by age, work, weight, and physiological state."));
            profile.AddParameter(new SpeciesBiologyParameter(
                "roughage_minimum_percent_of_body_weight", 1, "percent",
                "Using hay in horse diets",
                "https://extension.umn.edu/agriculture/animals-and-livestock/horse/hay-in-horse-diets",
                "University of Minnesota Extension",
                BiologicalEvidenceGrade.GovernmentOrUniversity,
                "Domestic horses; general minimum roughage guidance",
                "At least 1% of body weight as roughage; many horses consume more."));
            profile.AddParameter(new SpeciesBiologyParameter(
                "roughage_typical_percent_of_body_weight", 2, "percent",
                "Using hay in horse diets",
                "https://extension.umn.edu/agriculture/animals-and-livestock/horse/hay-in-horse-diets",
                "University of Minnesota Extension",
                BiologicalEvidenceGrade.GovernmentOrUniversity,
                "Most horses; general feeding guidance",
                "Common target for many horses, not a fixed requirement for every animal."));
            AddBodyConditionReferences(profile);
            return profile;
        }

        private static void AddBodyConditionReferences(SpeciesBiologyProfile profile)
        {
            profile.AddParameter(new SpeciesBiologyParameter(
                "horse_bcs_min_score", 1, "score",
                "Body Condition Scoring as Equine Management Tool",
                "https://www.aces.edu/blog/topics/farming/body-condition-scoring-as-equine-management-tool/",
                "Alabama Cooperative Extension System",
                BiologicalEvidenceGrade.GovernmentOrUniversity,
                "Domestic horses; Henneke 1–9 scale",
                "Lowest score on the Henneke body-condition scale; assessment uses visual appraisal and palpation of six anatomical regions."));
            profile.AddParameter(new SpeciesBiologyParameter(
                "horse_bcs_max_score", 9, "score",
                "Body Condition Scoring as Equine Management Tool",
                "https://www.aces.edu/blog/topics/farming/body-condition-scoring-as-equine-management-tool/",
                "Alabama Cooperative Extension System",
                BiologicalEvidenceGrade.GovernmentOrUniversity,
                "Domestic horses; Henneke 1–9 scale",
                "Highest score on the Henneke body-condition scale."));
            profile.AddParameter(new SpeciesBiologyParameter(
                "horse_bcs_general_min_score", 5, "score",
                "Body Condition Scoring as Equine Management Tool",
                "https://www.aces.edu/blog/topics/farming/body-condition-scoring-as-equine-management-tool/",
                "Alabama Cooperative Extension System",
                BiologicalEvidenceGrade.GovernmentOrUniversity,
                "Most adult horses; discipline may change preferred score",
                "Lower end of the generally ideal 5–6 range; use discipline-specific judgement."));
            profile.AddParameter(new SpeciesBiologyParameter(
                "horse_bcs_general_max_score", 6, "score",
                "Body Condition Scoring as Equine Management Tool",
                "https://www.aces.edu/blog/topics/farming/body-condition-scoring-as-equine-management-tool/",
                "Alabama Cooperative Extension System",
                BiologicalEvidenceGrade.GovernmentOrUniversity,
                "Most adult horses; discipline may change preferred score",
                "Upper end of the generally ideal 5–6 range."));
            profile.AddParameter(new SpeciesBiologyParameter(
                "horse_bcs_endurance_racing_min_score", 4, "score",
                "Feeding Strategies for Peak Performance in Horses",
                "https://fieldreport.caes.uga.edu/publications/B1365/feeding-strategies-for-peak-performance-in-horses/",
                "University of Georgia Extension",
                BiologicalEvidenceGrade.GovernmentOrUniversity,
                "Endurance and flat-racing horses",
                "Score 4 is described as acceptable for endurance or flat racing; the upper bound 5 is the general optimum for most disciplines. This is a broad reference band, not a universal target."));
            profile.AddParameter(new SpeciesBiologyParameter(
                "horse_bcs_endurance_racing_max_score", 5, "score",
                "Feeding Strategies for Peak Performance in Horses",
                "https://fieldreport.caes.uga.edu/publications/B1365/feeding-strategies-for-peak-performance-in-horses/",
                "University of Georgia Extension",
                BiologicalEvidenceGrade.GovernmentOrUniversity,
                "Endurance and flat-racing horses",
                "Score 5 is the general optimum for most disciplines; this broad reference band is not a universal target."));
        }
    }
}