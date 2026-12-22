using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class DairyMilkBenchmarkAssessmentTests
    {
        [Theory]
        [InlineData(1, 15, 26.4)]
        [InlineData(1, 94, 33.1)]
        [InlineData(3, 15, 38.0)]
        [InlineData(4, 51, 44.3)]
        public void ComparesHolsteinMeasuredYieldAgainstParitySpecificResearchMean(
            int parity, long dayInMilk, double referenceYield)
        {
            var cow = new AnimalIdentity(AnimalId.NewId(), "cattle", "holstein", "farm-1",
                AnimalSex.Female, default);
            var profile = CattleBiologyProfileFactory.Create();
            var assessment = new DairyMilkBenchmarkAssessmentEngine().Assess(
                cow, parity, dayInMilk, referenceYield + 1.5, profile);

            Assert.NotNull(assessment);
            Assert.Equal(referenceYield, assessment.ReferenceYieldKg);
            Assert.Equal(1.5, assessment.DifferenceFromReferenceKg);
            Assert.Equal((referenceYield + 1.5) / referenceYield * 100d,
                assessment.PercentOfReference, 6);
            Assert.Contains("US Holstein", assessment.PopulationScope);
        }


        [Theory]
        [InlineData(1, 180, 33.2)]
        [InlineData(2, 120, 42.4)]
        [InlineData(2, 270, 32.2)]
        public void UsesParitySpecificFiftyDayTestDayYieldIntervals(
            int parity, long dayInMilk, double referenceYield)
        {
            var cow = new AnimalIdentity(AnimalId.NewId(), "cattle", "holstein", "farm-1",
                AnimalSex.Female, default);
            var profile = CattleBiologyProfileFactory.Create();
            var assessment = new DairyMilkBenchmarkAssessmentEngine().Assess(
                cow, parity, dayInMilk, referenceYield, profile);

            Assert.NotNull(assessment);
            Assert.Equal(referenceYield, assessment.ReferenceYieldKg);
            Assert.Contains("US Holstein", assessment.PopulationScope);
        }

        [Fact]
        public void DoesNotExtrapolateBenchmarksToOtherParityOrDays()
        {
            var cow = new AnimalIdentity(AnimalId.NewId(), "cattle", "holstein", "farm-1",
                AnimalSex.Female, default);
            var profile = CattleBiologyProfileFactory.Create();
            var engine = new DairyMilkBenchmarkAssessmentEngine();

            Assert.Null(engine.Assess(cow, 2, 15, 25, profile));
            Assert.Null(engine.Assess(cow, 1, 30, 25, profile));
        }

        [Fact]
        public void RejectsNonHolsteinOrMaleCattle()
        {
            var male = new AnimalIdentity(AnimalId.NewId(), "cattle", "holstein", "farm-1",
                AnimalSex.Male, default);
            var jersey = new AnimalIdentity(AnimalId.NewId(), "cattle", "jersey", "farm-1",
                AnimalSex.Female, default);
            var engine = new DairyMilkBenchmarkAssessmentEngine();
            var profile = CattleBiologyProfileFactory.Create();

            Assert.Throws<System.InvalidOperationException>(() => engine.Assess(
                male, 1, 15, 20, profile));
            Assert.Throws<System.InvalidOperationException>(() => engine.Assess(
                jersey, 1, 15, 20, profile));
        }
    }
}