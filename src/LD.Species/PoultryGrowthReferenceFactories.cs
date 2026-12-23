using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Ross 308/308 FF as-hatched live-weight objectives. Daily values are retained
    /// only at the exact ages published by Aviagen; this is not a local-breed target.
    /// </summary>
    public static class Ross308GrowthReferenceFactory
    {
        private const string SourceTitle = "ROSS 308/308 FF BROILER: Performance Objectives (2022)";
        private const string SourceUri = "https://en.aviagen.com/assets/Tech_Center/Ross_Broiler/RossxRoss308-BroilerPerformanceObjectives2022-EN.pdf";
        private const string SourcePublisher = "Aviagen";
        private const string PopulationScope = "Ross 308 and Ross 308 FF as-hatched broilers; global 2022 performance objectives under good management and recommended nutrient levels. On-farm live weight includes feed in the intestinal tract. Climate, feed and management can reduce achieved performance.";

        public static AgeBandGrowthReference CreateAsHatched()
        {
            int[] grams =
            {
                44, 62, 81, 102, 125, 151, 181, 213, 249, 288,
                330, 376, 425, 477, 533, 592, 655, 720, 789, 860,
                935, 1012, 1092, 1174, 1258, 1345, 1434, 1524, 1616, 1710,
                1805, 1901, 1999, 2097, 2196, 2296, 2396, 2496, 2597, 2697,
                2798, 2898, 2998, 3097, 3197, 3295, 3393, 3490, 3586, 3681,
                3776, 3869, 3961, 4052, 4142, 4230, 4318
            };
            var points = new AgeBandGrowthPoint[grams.Length];
            for (int day = 0; day < grams.Length; day++)
                points[day] = new AgeBandGrowthPoint(day, day, grams[day] / 1000.0);

            return new AgeBandGrowthReference("chicken", "ross-308", "As-hatched; mixed-sex reference",
                points, SourceTitle, SourceUri, SourcePublisher, PopulationScope,
                BiologicalEvidenceGrade.IndustryReference);
        }
    }

    /// <summary>
    /// Seasonal Pekin duck mean live-weight targets averaged across Cherry Valley
    /// and Orvia commercial strains. Each season remains a separate reference.
    /// </summary>
    public static class PekinDuckGrowthReferenceFactory
    {
        private const string SourceTitle = "GeflügelWohl im Fokus — Fachwissen für eine tiergerechte Pekingentenmast (Table 5, 2023)";
        private const string SourceUri = "https://www.fokus-tierwohl.de/en/gefluegel/fachinformationen-wassergefluegel/01-pekingentenmast/druckversion";
        private const string SourcePublisher = "Netzwerk Fokus Tierwohl; source data: Duck-Tec Brüterei GmbH (May 2023)";
        private const string PopulationScope = "Pekin duck seasonal mean targets averaged across Cherry Valley and Orvia strains. These are commercial strain benchmarks, not Indonesian local-duck targets; season differences are retained and are not standard deviations.";

        public static AgeBandGrowthReference CreateSpring() =>
            Create("Spring", new[] { 55, 246, 702, 1386, 2130, 2490, 2782, 3216 });

        public static AgeBandGrowthReference CreateSummer() =>
            Create("Summer", new[] { 55, 264, 722, 1344, 2085, 2350, 2678, 3082 });

        public static AgeBandGrowthReference CreateAutumn() =>
            Create("Autumn", new[] { 55, 238, 730, 1385, 2117, 2500, 2796, 3241 });

        public static AgeBandGrowthReference CreateWinter() =>
            Create("Winter", new[] { 56, 245, 709, 1335, 2092, 2470, 2807, 3331 });

        private static AgeBandGrowthReference Create(string season, int[] grams)
        {
            long[] ages = { 0, 7, 14, 21, 28, 32, 35, 42 };
            var points = new AgeBandGrowthPoint[ages.Length];
            for (int i = 0; i < ages.Length; i++)
                points[i] = new AgeBandGrowthPoint(ages[i], ages[i], grams[i] / 1000.0);

            return new AgeBandGrowthReference("duck", "pekin", "Population; sex not separately specified; " + season + " seasonal mean",
                points, SourceTitle, SourceUri, SourcePublisher,
                PopulationScope + " Season: " + season + ".", BiologicalEvidenceGrade.IndustryReference);
        }
    }
}
