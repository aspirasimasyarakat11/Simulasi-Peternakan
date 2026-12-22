using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class PoultryPerformanceReferenceTests
    {
        [Fact]
        public void Ross308AsHatchedReferenceRetainsDailyWeightFeedAndFcrObjectives()
        {
            var reference = Ross308BroilerPerformanceFactory.CreateAsHatched();

            Assert.Equal("chicken", reference.SpeciesCode);
            Assert.Equal("ross-308", reference.BreedId);
            Assert.Equal(57, reference.Points.Count);
            Assert.Equal(BiologicalEvidenceGrade.IndustryReference, reference.EvidenceGrade);

            var placement = reference.FindPoint(0);
            Assert.Equal(0.044, placement.BodyWeightKg, 6);
            Assert.Null(placement.DailyFeedIntakeKg);

            var weekOne = reference.FindPoint(7);
            Assert.Equal(0.213, weekOne.BodyWeightKg, 6);
            Assert.Equal(0.035, weekOne.DailyFeedIntakeKg.Value, 6);
            Assert.Equal(0.166, weekOne.CumulativeFeedIntakeKg.Value, 6);
            Assert.Equal(0.780, weekOne.FeedConversionRatio.Value, 6);

            var day21 = reference.FindPoint(21);
            Assert.Equal(1.012, day21.BodyWeightKg, 6);
            Assert.Equal(1.155, day21.CumulativeFeedIntakeKg.Value, 6);
            Assert.Equal(1.142, day21.FeedConversionRatio.Value, 6);

            var day42 = reference.FindPoint(42);
            Assert.Equal(2.998, day42.BodyWeightKg, 6);
            Assert.Equal(0.207, day42.DailyFeedIntakeKg.Value, 6);
            Assert.Equal(4.586, day42.CumulativeFeedIntakeKg.Value, 6);
            Assert.Equal(1.531, day42.FeedConversionRatio.Value, 6);

            var day56 = reference.FindPoint(56);
            Assert.Equal(4.318, day56.BodyWeightKg, 6);
            Assert.Equal(0.234, day56.DailyFeedIntakeKg.Value, 6);
            Assert.Equal(7.733, day56.CumulativeFeedIntakeKg.Value, 6);
            Assert.Equal(1.793, day56.FeedConversionRatio.Value, 6);
            Assert.Null(reference.FindPoint(57));
        }

        [Fact]
        public void PekinDuckReferencePreservesSeasonalMeanAndObservedRange()
        {
            var reference = PekinDuckGrowthReferenceFactory.Create();

            Assert.Equal("duck", reference.SpeciesCode);
            Assert.Equal("pekin", reference.BreedId);
            Assert.Equal(8, reference.Points.Count);
            var day7 = reference.FindPoint(7);
            Assert.Equal(0.24825, day7.BodyWeightKg, 6);
            Assert.Equal(0.238, day7.MinimumWeightKg, 6);
            Assert.Equal(0.264, day7.MaximumWeightKg, 6);
            var day42 = reference.FindPoint(42);
            Assert.Equal(3.2175, day42.BodyWeightKg, 6);
            Assert.Equal(3.082, day42.MinimumWeightKg, 6);
            Assert.Equal(3.331, day42.MaximumWeightKg, 6);
            Assert.Null(reference.FindPoint(33));
        }

        [Fact]
        public void PoultryPerformancePointRejectsNegativeOrInvalidMeasurements()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                new PoultryPerformancePoint(-1, 0.1, null, null, null));
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                new PoultryPerformancePoint(1, 0.1, -0.01, null, null));
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                new PoultryPerformancePoint(1, 0.1, null, null, double.NaN));
        }
    }
}
