namespace LivestockDynasty.Species
{
    /// <summary>
    /// Evidence-seeded beef-cattle reference profile. These herd-management ranges are not
    /// universal breed constants and must not be silently applied to dairy or every genotype.
    /// </summary>
    public static class CattleBeefBiologyProfileFactory
    {
        private const string NebraskaTitle = "FAQ: Pregnant cows, timing of pregnancy, open cows, pregnancy rate";
        private const string NebraskaUri = "https://beef.unl.edu/faq/pregnant-cows/";
        private const string MississippiTitle = "Mississippi Beef Cattle Producer Pocket Guide";
        private const string MississippiUri = "https://www.extension.msstate.edu/publications/mississippi-beef-cattle-producer-pocket-guide";
        private const string OklahomaTitle = "Beef cow-calf management guide";
        private const string OklahomaUri = "https://extension.oregonstate.edu/catalog/em-9327-beef-cow-calf-management-guide";
        private const string BodyConditionTitle = "Body Condition Scoring of Cows";
        private const string BodyConditionUri = "https://extension.okstate.edu/fact-sheets/body-condition-scoring-of-cows";

        public static SpeciesBiologyProfile Create()
        {
            var profile = new SpeciesBiologyProfile(
                "cattle", 3, "reference-seeded-beef-herd-needs-breed-and-system-validation");

            Add(profile, "gestation_duration_average_days", 283, "day", NebraskaTitle, NebraskaUri,
                "University of Nebraska–Lincoln Extension", "Most common cattle breeds",
                "Backward-compatible reference key; common average, not a breed constant.");
            Add(profile, "gestation_average_days", 283, "day", NebraskaTitle, NebraskaUri,
                "University of Nebraska–Lincoln Extension", "Most common cattle breeds",
                "Common reference average; gestation varies by breed and calf sex.");
            Add(profile, "gestation_min_days", 279, "day", NebraskaTitle, NebraskaUri,
                "University of Nebraska–Lincoln Extension", "Cattle reference range",
                "Lower end of the reported 279–287 day range; not a hard biological limit.");
            Add(profile, "gestation_max_days", 287, "day", NebraskaTitle, NebraskaUri,
                "University of Nebraska–Lincoln Extension", "Cattle reference range",
                "Upper end of the reported 279–287 day range; not a hard biological limit.");

            Add(profile, "estrous_cycle_average_days", 21, "day", MississippiTitle, MississippiUri,
                "Mississippi State University Extension", "Beef cattle",
                "Average cycle length; individual and management variation must be represented.");
            Add(profile, "estrous_cycle_min_days", 17, "day", MississippiTitle, MississippiUri,
                "Mississippi State University Extension", "Beef cattle",
                "Reported reference range lower end.");
            Add(profile, "estrous_cycle_max_days", 24, "day", MississippiTitle, MississippiUri,
                "Mississippi State University Extension", "Beef cattle",
                "Reported reference range upper end.");

            Add(profile, "postpartum_first_estrus_average_days", 45, "day", MississippiTitle, MississippiUri,
                "Mississippi State University Extension", "Beef cows",
                "Reported average; condition, parity, calving difficulty and nutrition affect recovery.");
            Add(profile, "postpartum_first_estrus_min_days", 16, "day", MississippiTitle, MississippiUri,
                "Mississippi State University Extension", "Beef cows",
                "Reported range lower end, not a guaranteed minimum.");
            Add(profile, "postpartum_first_estrus_max_days", 90, "day", MississippiTitle, MississippiUri,
                "Mississippi State University Extension", "Beef cows",
                "Reported range upper end; poor condition or difficult calving can extend recovery.");

            Add(profile, "heifer_target_mature_weight_min_percent", 60, "percent", OklahomaTitle, OklahomaUri,
                "Oregon State University Extension Service", "Beef replacement heifers",
                "Management target at first breeding; use individual mature-weight estimate.");
            Add(profile, "heifer_target_mature_weight_max_percent", 65, "percent", OklahomaTitle, OklahomaUri,
                "Oregon State University Extension Service", "Beef replacement heifers",
                "Management target at first breeding; not an age-only eligibility rule.");

            Add(profile, "beef_bcs_min_score", 1, "score", BodyConditionTitle, BodyConditionUri,
                "Oklahoma State University Extension", "Beef cows; 1–9 body condition scale",
                "Scale minimum; visual/palpation assessment of relative body energy reserves.");
            Add(profile, "beef_bcs_max_score", 9, "score", BodyConditionTitle, BodyConditionUri,
                "Oklahoma State University Extension", "Beef cows; 1–9 body condition scale",
                "Scale maximum; visual/palpation assessment of relative body energy reserves.");
            Add(profile, "beef_bcs_target_calving_min_score", 5, "score", BodyConditionTitle, BodyConditionUri,
                "Oklahoma State University Extension", "Mature beef cows at calving",
                "Lower end of the 5–6 target range; management reference, not a diagnosis.");
            Add(profile, "beef_bcs_target_calving_max_score", 6, "score", BodyConditionTitle, BodyConditionUri,
                "Oklahoma State University Extension", "Mature beef cows at calving",
                "Upper end of the 5–6 target range; heifers and individual systems may differ.");

            return profile;
        }

        private static void Add(SpeciesBiologyProfile profile, string code, double value,
            string unit, string title, string uri, string publisher, string scope, string notes)
        {
            profile.AddParameter(new SpeciesBiologyParameter(code, value, unit, title, uri,
                publisher, BiologicalEvidenceGrade.GovernmentOrUniversity, scope, notes));
        }
    }
}