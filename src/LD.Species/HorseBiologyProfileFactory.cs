namespace LivestockDynasty.Species
{
    /// <summary>Starter equine biology references; not a complete breed or racing-performance model.</summary>
    public static class HorseBiologyProfileFactory
    {
        public static SpeciesBiologyProfile Create()
        {
            var profile = new SpeciesBiologyProfile("horse", 1,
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
            return profile;
        }
    }
}