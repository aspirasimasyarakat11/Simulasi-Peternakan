namespace LivestockDynasty.Species
{
    /// <summary>Evidence-seeded swine reproduction and gestation-stage reference.</summary>
    public static class PigBiologyProfileFactory
    {
        private const string GestationTitle = "How Gestation Shapes Piglet Outcomes";
        private const string GestationUri = "https://extension.psu.edu/how-gestation-shapes-piglet-outcomes";
        private const string BreedingTitle = "So You Want to Raise Hogs?";
        private const string BreedingUri = "https://extension.psu.edu/so-you-want-to-raise-hogs";

        public static SpeciesBiologyProfile Create()
        {
            var profile = new SpeciesBiologyProfile("pig", 2,
                "reference-seeded-commercial-swine-needs-genotype-and-system-validation");
            Add(profile, "gestation_duration_average_days", 114, "day", GestationTitle, GestationUri,
                "Penn State Extension", "Domestic pig; approximate population average",
                "Backward-compatible average alias; newer extension reference reports approximately 114 days.");
            Add(profile, "gestation_average_days", 114, "day", GestationTitle, GestationUri,
                "Penn State Extension", "Domestic pig; approximate population average",
                "Recent extension reference reports approximately 114 days; individual farrowing dates vary.");
            Add(profile, "gestation_early_stage_end_day", 30, "day", GestationTitle, GestationUri,
                "Penn State Extension", "Domestic pig; gestation management",
                "Reference early-gestation window, days 0–30.");
            Add(profile, "gestation_mid_stage_end_day", 70, "day", GestationTitle, GestationUri,
                "Penn State Extension", "Domestic pig; gestation management",
                "Reference mid-gestation window, days 30–70.");
            Add(profile, "gestation_late_stage_end_day", 114, "day", GestationTitle, GestationUri,
                "Penn State Extension", "Domestic pig; gestation management",
                "Reference late-gestation window, days 70–114; increasing fetal nutrient demand.");
            Add(profile, "estrous_cycle_min_days", 18, "day", BreedingTitle, BreedingUri,
                "Penn State Extension", "Domestic pigs; sow cycle",
                "Reported usual estrous-cycle range 18–21 days.");
            Add(profile, "estrous_cycle_max_days", 21, "day", BreedingTitle, BreedingUri,
                "Penn State Extension", "Domestic pigs; sow cycle",
                "Reported usual estrous-cycle range 18–21 days.");
            Add(profile, "gilt_puberty_typical_months", 6, "month", BreedingTitle, BreedingUri,
                "Penn State Extension", "Domestic pigs; gilts",
                "Most gilts reach puberty by about six months; puberty is not itself a breeding-readiness guarantee.");
            Add(profile, "gilt_breeding_capable_typical_months", 7, "month", BreedingTitle, BreedingUri,
                "Penn State Extension", "Domestic pigs; gilts",
                "Most gilts are capable of breeding by about seven months; body condition and management still matter.");
            AddConditionReferences(profile);
            return profile;
        }

        private static void AddConditionReferences(SpeciesBiologyProfile profile)
        {
            const string title = "Feeding Level of Gestating Sows";
            const string uri = "https://www.porkgateway.iastate.edu/resource/feeding-level-gestating-sows";
            const string publisher = "Iowa State University Extension and Outreach / Pork Information Gateway";
            AddCondition(profile, "sow_bcs_min_score", 1, title, uri, publisher, "Breeding sows; 1–5 scale", "Lower bound of the sow body-condition score scale.");
            AddCondition(profile, "sow_bcs_max_score", 5, title, uri, publisher, "Breeding sows; 1–5 scale", "Upper bound of the sow body-condition score scale.");
            AddCondition(profile, "sow_bcs_breeding_min_score", 2.5, title, uri, publisher, "Sows at breeding", "Lower end of the 2.5–3.0 target at breeding.");
            AddCondition(profile, "sow_bcs_breeding_max_score", 3.0, title, uri, publisher, "Sows at breeding", "Upper end of the 2.5–3.0 target at breeding.");
            AddCondition(profile, "sow_bcs_mid_gestation_min_score", 3.0, title, uri, publisher, "Sows at mid-gestation", "Reference target at mid-gestation.");
            AddCondition(profile, "sow_bcs_mid_gestation_max_score", 3.0, title, uri, publisher, "Sows at mid-gestation", "Reference target at mid-gestation.");
            AddCondition(profile, "sow_bcs_pre_farrowing_min_score", 3.0, title, uri, publisher, "Sows approximately 14 days before farrowing", "Reference target approximately 14 days before farrowing.");
            AddCondition(profile, "sow_bcs_pre_farrowing_max_score", 3.0, title, uri, publisher, "Sows approximately 14 days before farrowing", "Reference target approximately 14 days before farrowing.");
        }

        private static void AddCondition(SpeciesBiologyProfile profile, string code, double value,
            string title, string uri, string publisher, string scope, string notes)
        {
            profile.AddParameter(new SpeciesBiologyParameter(code, value, "score", title, uri,
                publisher, BiologicalEvidenceGrade.GovernmentOrUniversity, scope, notes));
        }

        private static void Add(SpeciesBiologyProfile profile, string code, double value,
            string unit, string title, string uri, string publisher, string scope, string notes)
        {
            profile.AddParameter(new SpeciesBiologyParameter(code, value, unit, title, uri,
                publisher, BiologicalEvidenceGrade.GovernmentOrUniversity, scope, notes));
        }
    }
}