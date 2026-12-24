using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    /// <summary>
    /// Sex-specific KUB chicken population means reported for Teluk Cati, South Kalimantan.
    /// These are exact-age population points, not a universal KUB curve.
    /// </summary>
    public static class KubChickenGrowthReferenceFactory
    {
        private const string SourceTitle = "Development of KUB Chicken in South Kalimantan";
        private const string SourceUri = "https://doi.org/10.14334/wartazoa.v27i1.1303";
        private const string Publisher = "WARTAZOA, 27(1), 45–52 (2017)";

        public static AgeBandGrowthReference Create(AnimalSex sex)
        {
            if (sex != AnimalSex.Male && sex != AnimalSex.Female)
                throw new System.ArgumentOutOfRangeException(nameof(sex));
            bool male = sex == AnimalSex.Male;
            var points = male
                ? new[]
                {
                    new AgeBandGrowthPoint(1, 1, 0.03150),
                    new AgeBandGrowthPoint(30, 30, 0.500),
                    new AgeBandGrowthPoint(60, 60, 0.650),
                    new AgeBandGrowthPoint(90, 90, 0.750),
                    new AgeBandGrowthPoint(120, 120, 0.900),
                    new AgeBandGrowthPoint(150, 150, 1.650),
                    new AgeBandGrowthPoint(180, 180, 1.800)
                }
                : new[]
                {
                    new AgeBandGrowthPoint(1, 1, 0.03012),
                    new AgeBandGrowthPoint(30, 30, 0.475),
                    new AgeBandGrowthPoint(60, 60, 0.555),
                    new AgeBandGrowthPoint(90, 90, 0.675),
                    new AgeBandGrowthPoint(120, 120, 0.825),
                    new AgeBandGrowthPoint(150, 150, 1.600),
                    new AgeBandGrowthPoint(180, 180, 1.750)
                };

            return new AgeBandGrowthReference("chicken", "kub", male ? "Male" : "Female",
                points, SourceTitle, SourceUri, Publisher,
                "KUB chickens in Teluk Cati Village, Hulu Sungai Utara, South Kalimantan; reported means at 1 day and 1–6 months. The article reproduces data attributed to Suryana et al. (2014). Local population and management context; not a universal KUB target. No standard deviations reported in the cited table.",
                BiologicalEvidenceGrade.PeerReviewed);
        }
    }
}
