namespace LivestockDynasty.Species
{
    /// <summary>
    /// Evidence-seeded dairy-cow lactation reference. This is a separate management
    /// profile from beef cattle; milk yield curves and feed requirements remain breed,
    /// parity, and production-system dependent and are not fabricated here.
    /// </summary>
    public static class CattleDairyBiologyProfileFactory
    {
        private const string UnhTitle = "Understanding the Lactation Curve in Dairy Cows";
        private const string UnhUri = "https://extension.unh.edu/blog/2025/09/understanding-lactation-curve-dairy-cows";
        private const string MerckTitle = "Animal and Herd Productivity in Dairy Cattle";
        private const string MerckUri = "https://www.merckvetmanual.com/management-and-nutrition/preventive-health-care-and-husbandry-of-dairy-cattle/animal-and-herd-productivity-in-dairy-cattle";

        public static SpeciesBiologyProfile Create()
        {
            var profile = new SpeciesBiologyProfile("cattle", 1,
                "reference-seeded-dairy-lactation-needs-breed-parity-and-system-validation");

            Add(profile, "dairy_lactation_reference_days", 305, "day", UnhTitle, UnhUri,
                "University of New Hampshire Extension", "Dairy cows; general lactation management",
                "Approximate conventional lactation length; individual lactation curves vary.");
            Add(profile, "dairy_early_lactation_start_day", 14, "day", UnhTitle, UnhUri,
                "University of New Hampshire Extension", "Dairy cows",
                "Reference start of the early-lactation phase after the immediate post-calving period.");
            Add(profile, "dairy_early_lactation_end_day", 100, "day", UnhTitle, UnhUri,
                "University of New Hampshire Extension", "Dairy cows",
                "Reference end of early lactation.");
            Add(profile, "dairy_mid_lactation_end_day", 200, "day", UnhTitle, UnhUri,
                "University of New Hampshire Extension", "Dairy cows",
                "Reference end of mid lactation; late lactation follows to approximately day 305.");
            Add(profile, "dairy_peak_milk_day_min", 40, "day", UnhTitle, UnhUri,
                "University of New Hampshire Extension", "Mature dairy cows; early lactation",
                "Lower end of reported 40–70 day peak window; first-lactation cows may peak later.");
            Add(profile, "dairy_peak_milk_day_max", 70, "day", UnhTitle, UnhUri,
                "University of New Hampshire Extension", "Mature dairy cows; early lactation",
                "Upper end of reported 40–70 day peak window; first-lactation cows may peak later.");
            Add(profile, "dairy_first_lactation_peak_day_min", 70, "day", UnhTitle, UnhUri,
                "University of New Hampshire Extension", "First-lactation dairy cows",
                "Lower end of reported 70–100 day first-lactation peak window.");
            Add(profile, "dairy_first_lactation_peak_day_max", 100, "day", UnhTitle, UnhUri,
                "University of New Hampshire Extension", "First-lactation dairy cows",
                "Upper end of reported 70–100 day first-lactation peak window.");
            Add(profile, "dairy_dry_period_min_days", 45, "day", MerckTitle, MerckUri,
                "Merck Veterinary Manual", "Dairy cows",
                "Lower end of general recommended 6–8 week dry period.");
            Add(profile, "dairy_dry_period_max_days", 60, "day", MerckTitle, MerckUri,
                "Merck Veterinary Manual", "Dairy cows",
                "Upper end of general recommended 6–8 week dry period.");
            AddPeerReviewed(profile, "holstein_parity1_day15_yield_kg", 26.4, "kg/day",
                "Modeling Extended Lactations of Holsteins",
                "https://www.journalofdairyscience.org/article/S0022-0302%2807%2971849-0/fulltext",
                "Journal of Dairy Science / USDA AIPL database",
                "US Holstein cows, first parity, 305-day lactations, calvings 1997–2003",
                "Observed mean day-15 yield from a large test-day dataset; not an Indonesian herd target.");
            AddPeerReviewed(profile, "holstein_parity1_peak_yield_kg", 33.1, "kg/day",
                "Modeling Extended Lactations of Holsteins",
                "https://www.journalofdairyscience.org/article/S0022-0302%2807%2971849-0/fulltext",
                "Journal of Dairy Science / USDA AIPL database",
                "US Holstein cows, first parity, 305-day lactations, calvings 1997–2003",
                "Observed mean peak daily yield; population benchmark, not a guaranteed individual output.");
            AddPeerReviewed(profile, "holstein_parity1_peak_day", 94, "day in milk",
                "Modeling Extended Lactations of Holsteins",
                "https://www.journalofdairyscience.org/article/S0022-0302%2807%2971849-0/fulltext",
                "Journal of Dairy Science / USDA AIPL database",
                "US Holstein cows, first parity, 305-day lactations, calvings 1997–2003",
                "Observed mean day of peak yield.");
            AddPeerReviewed(profile, "holstein_parity3plus_day15_yield_kg", 38.0, "kg/day",
                "Modeling Extended Lactations of Holsteins",
                "https://www.journalofdairyscience.org/article/S0022-0302%2807%2971849-0/fulltext",
                "Journal of Dairy Science / USDA AIPL database",
                "US Holstein cows, third and greater parity, 305-day lactations, calvings 1997–2003",
                "Observed mean day-15 yield; not a universal breed constant.");
            AddPeerReviewed(profile, "holstein_parity3plus_peak_yield_kg", 44.3, "kg/day",
                "Modeling Extended Lactations of Holsteins",
                "https://www.journalofdairyscience.org/article/S0022-0302%2807%2971849-0/fulltext",
                "Journal of Dairy Science / USDA AIPL database",
                "US Holstein cows, third and greater parity, 305-day lactations, calvings 1997–2003",
                "Observed mean peak daily yield; population benchmark, not a guaranteed individual output.");
            AddPeerReviewed(profile, "holstein_parity3plus_peak_day", 51, "day in milk",
                "Modeling Extended Lactations of Holsteins",
                "https://www.journalofdairyscience.org/article/S0022-0302%2807%2971849-0/fulltext",
                "Journal of Dairy Science / USDA AIPL database",
                "US Holstein cows, third and greater parity, 305-day lactations, calvings 1997–2003",
                "Observed mean day of peak yield.");

            return profile;
        }


        private static void AddPeerReviewed(SpeciesBiologyProfile profile, string code,
            double value, string unit, string title, string uri, string publisher,
            string scope, string notes)
        {
            profile.AddParameter(new SpeciesBiologyParameter(code, value, unit, title, uri,
                publisher, BiologicalEvidenceGrade.PeerReviewed, scope, notes));
        }

        private static void Add(SpeciesBiologyProfile profile, string code, double value,
            string unit, string title, string uri, string publisher, string scope, string notes)
        {
            profile.AddParameter(new SpeciesBiologyParameter(code, value, unit, title, uri,
                publisher, BiologicalEvidenceGrade.GovernmentOrUniversity, scope, notes));
        }
    }
}