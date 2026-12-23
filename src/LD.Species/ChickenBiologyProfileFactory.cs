namespace LivestockDynasty.Species
{
    /// <summary>Evidence-seeded chicken incubation and laying references; strain-level production remains configurable.</summary>
    public static class ChickenBiologyProfileFactory
    {
        public static SpeciesBiologyProfile Create()
        {
            var profile = new SpeciesBiologyProfile("chicken", 2,
                "reference-seeded-chicken-needs-strain-and-light-management-validation");
            Add(profile, "egg_incubation_days", 21, "day",
                "Hatching", "https://extension.psu.edu/programs/4-h/counties/montgomery/programs/school-enrichment/embryology/hatching",
                "Pennsylvania 4-H / Penn State Extension", "Domestic chicken eggs",
                "Chicken eggs generally hatch after 21 days in an incubator.");
            Add(profile, "commercial_layer_onset_days", 140, "day",
                "Raising layer chicks and pullets", "https://extension.umn.edu/agriculture/animals-and-livestock/poultry/raising-layer-chicks-and-pullets",
                "University of Minnesota Extension", "Commercial layer pullets",
                "Approximate 20-week start of laying mash/laying; actual sexual maturity varies by strain and growth.");
            Add(profile, "backyard_layer_onset_days", 180, "day",
                "Raising chickens for eggs", "https://extension.umn.edu/agriculture/animals-and-livestock/poultry/raising-chickens-for-eggs",
                "University of Minnesota Extension", "Backyard hens",
                "Hens begin laying at around six months; not a universal breed threshold.");
            Add(profile, "laying_light_hours_min", 12, "hour", 
                "Raising chickens for eggs", "https://extension.umn.edu/agriculture/animals-and-livestock/poultry/raising-chickens-for-eggs",
                "University of Minnesota Extension", "Laying hens",
                "Lower end of 12–14 hours of daily light described for continued laying.");
            Add(profile, "laying_light_hours_max", 14, "hour",
                "Raising chickens for eggs", "https://extension.umn.edu/agriculture/animals-and-livestock/poultry/raising-chickens-for-eggs",
                "University of Minnesota Extension", "Laying hens",
                "Upper end of 12–14 hours of daily light described for continued laying.");
            Add(profile, "broiler_processing_age_min_weeks", 7, "week",
                "Raising chickens for meat", "https://extension.umn.edu/agriculture/animals-and-livestock/poultry/raising-chickens-for-meat",
                "University of Minnesota Extension", "Commercial broiler/fryer crosses",
                "Common processing window begins around 7 weeks; breed and target weight change the endpoint.");
            Add(profile, "broiler_processing_age_max_weeks", 9, "week",
                "Raising chickens for meat", "https://extension.umn.edu/agriculture/animals-and-livestock/poultry/raising-chickens-for-meat",
                "University of Minnesota Extension", "Commercial broiler/fryer crosses",
                "Common broiler/fryer processing window around 7–9 weeks; slower-growing breeds differ.");
            Add(profile, "broiler_live_weight_min_lb", 3, "lb",
                "Raising chickens for meat", "https://extension.umn.edu/agriculture/animals-and-livestock/poultry/raising-chickens-for-meat",
                "University of Minnesota Extension", "Commercial broiler/fryer crosses",
                "Typical live-weight range at 7–9 weeks; not a breed-independent guarantee.");
            Add(profile, "broiler_live_weight_max_lb", 5, "lb",
                "Raising chickens for meat", "https://extension.umn.edu/agriculture/animals-and-livestock/poultry/raising-chickens-for-meat",
                "University of Minnesota Extension", "Commercial broiler/fryer crosses",
                "Typical live-weight range at 7–9 weeks; not a breed-independent guarantee.");
            AddKubLayerReferences(profile);
            return profile;
        }

        private static void AddKubLayerReferences(SpeciesBiologyProfile profile)
        {
            const string title = "Potensi Ayam KUB-1 berdasarkan SNI 8405-1:2017";
            const string uri = "https://jatim.brmp.pertanian.go.id/storage/assets/uploads/file/RGq9M04zJbCQXnvuJNfRHVlUCjEZkGgNTLNVDnfX.pdf";
            const string publisher = "Balai Standardisasi Instrumen Pertanian Jawa Timur, Kementerian Pertanian; data standard SNI 8405-1:2017";
            const string scope = "Ayam KUB-1; parent stock/layer strain reference; Indonesian management context.";
            Add(profile, "kub_layer_first_lay_age_min_weeks", 20, "week", title, uri, publisher, scope, "Lower end of the 20–22 week first-lay age reference.");
            Add(profile, "kub_layer_first_lay_age_max_weeks", 22, "week", title, uri, publisher, scope, "Upper end of the 20–22 week first-lay age reference.");
            Add(profile, "kub_layer_first_lay_body_weight_min_kg", 1.2, "kg", title, uri, publisher, scope, "Lower end of the 1.2–1.5 kg body-weight range at first lay.");
            Add(profile, "kub_layer_first_lay_body_weight_max_kg", 1.5, "kg", title, uri, publisher, scope, "Upper end of the 1.2–1.5 kg body-weight range at first lay.");
            Add(profile, "kub_layer_first_egg_weight_min_g", 36, "g", title, uri, publisher, scope, "Lower end of the 36–45 g egg-weight reference.");
            Add(profile, "kub_layer_first_egg_weight_max_g", 45, "g", title, uri, publisher, scope, "Upper end of the 36–45 g egg-weight reference.");
            Add(profile, "kub_layer_annual_egg_count_min", 160, "egg/year", title, uri, publisher, scope, "Lower end of the 160–180 eggs per hen per year production reference.");
            Add(profile, "kub_layer_annual_egg_count_max", 180, "egg/year", title, uri, publisher, scope, "Upper end of the 160–180 eggs per hen per year production reference.");
            const string henDayTitle = "Panduan Pemeliharaan Ayam Kampung Unggul Badan Litbang Pertanian";
            const string henDayUri = "https://repository.pertanian.go.id/server/api/core/bitstreams/e555afb5-e515-4726-a15b-c4e299260985/content";
            const string henDayPublisher = "Balai Penelitian Ternak / Kementerian Pertanian";
            Add(profile, "kub_layer_hen_day_min_percent", 44, "percent", henDayTitle, henDayUri, henDayPublisher, scope, "Lower end of the 44–70% hen-day production range reported in the KUB-1 husbandry guide.");
            Add(profile, "kub_layer_hen_day_max_percent", 70, "percent", henDayTitle, henDayUri, henDayPublisher, scope, "Upper end of the 44–70% hen-day production range reported in the KUB-1 husbandry guide.");
            Add(profile, "kub_layer_hen_day_average_percent", 50, "percent", henDayTitle, henDayUri, henDayPublisher, scope, "Reported average hen-day production in the KUB-1 husbandry guide.");
            Add(profile, "kub_layer_peak_hen_day_min_percent", 65, "percent", title, uri, publisher, scope, "Lower end of the 65–70% peak production range.");
            Add(profile, "kub_layer_peak_hen_day_max_percent", 70, "percent", title, uri, publisher, scope, "Upper end of the 65–70% peak production range.");
            Add(profile, "kub_layer_daily_feed_min_g", 85, "g/day", title, uri, publisher, scope, "Lower end of the 85–90 g per bird per day feed-intake reference.");
            Add(profile, "kub_layer_daily_feed_max_g", 90, "g/day", title, uri, publisher, scope, "Upper end of the 85–90 g per bird per day feed-intake reference.");
        }

        private static void Add(SpeciesBiologyProfile profile, string code, double value,
            string unit, string title, string uri, string publisher, string scope, string notes)
        {
            profile.AddParameter(new SpeciesBiologyParameter(code, value, unit, title, uri,
                publisher, BiologicalEvidenceGrade.GovernmentOrUniversity, scope, notes));
        }
    }
}