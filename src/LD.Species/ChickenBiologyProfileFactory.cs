namespace LivestockDynasty.Species
{
    /// <summary>Evidence-seeded chicken incubation and laying references; strain-level production remains configurable.</summary>
    public static class ChickenBiologyProfileFactory
    {
        public static SpeciesBiologyProfile Create()
        {
            var profile = new SpeciesBiologyProfile("chicken", 1,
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