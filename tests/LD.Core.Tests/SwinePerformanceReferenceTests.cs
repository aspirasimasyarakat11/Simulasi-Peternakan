using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SwinePerformanceReferenceTests
    {
        [Fact]
        public void IowaStateCommercialSwineReferenceRetainsAgeWeightFeedAndFcr()
        {
            var reference = IowaStateCommercialSwinePerformanceFactory.Create();

            Assert.Equal("us-commercial-genetics", reference.PopulationId);
            Assert.Equal(11, reference.Points.Count);
            Assert.Equal(BiologicalEvidenceGrade.GovernmentOrUniversity, reference.EvidenceGrade);

            var sixWeeks = reference.FindPoint(6);
            Assert.Equal(27 * 0.45359237, sixWeeks.BodyWeightKg, 6);
            Assert.Equal(0.5 * 0.45359237, sixWeeks.DailyGainKg, 6);
            Assert.Equal(0.6 * 0.45359237, sixWeeks.DailyFeedIntakeKg, 6);
            Assert.Equal(1.2, sixWeeks.FeedConversionRatio, 6);

            var twentySixWeeks = reference.FindPoint(26);
            Assert.Equal(305 * 0.45359237, twentySixWeeks.BodyWeightKg, 6);
            Assert.Equal(2.2 * 0.45359237, twentySixWeeks.DailyGainKg, 6);
            Assert.Equal(9.2 * 0.45359237, twentySixWeeks.DailyFeedIntakeKg, 6);
            Assert.Equal(4.2, twentySixWeeks.FeedConversionRatio, 6);
            Assert.Null(reference.FindPoint(13));
        }
    }
}
