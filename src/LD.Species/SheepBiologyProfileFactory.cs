namespace LivestockDynasty.Species
{
    /// <summary>Separate meat- and wool-sheep gestation ranges; no universal sheep duration.</summary>
    public static class SheepBiologyProfileFactory
    {
        private const string SourceTitle = "So You Want to Raise Sheep or Goats?";
        private const string SourceUri = "https://extension.psu.edu/so-you-want-to-raise-sheep-or-goats";

        public static SpeciesBiologyProfile Create()
        {
            var profile = new SpeciesBiologyProfile("sheep", 1,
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
            return profile;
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