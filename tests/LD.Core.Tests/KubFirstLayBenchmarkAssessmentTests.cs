using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class KubFirstLayBenchmarkAssessmentTests
    {
        private static AnimalIdentity Hen(string breed = "kub-1", AnimalSex sex = AnimalSex.Female,
            bool birthTimeKnown = true) =>
            new AnimalIdentity(AnimalId.NewId(), "chicken", breed, "farm-1", sex,
                new SimulationTime(0), birthTimeKnown: birthTimeKnown);

        [Fact]
        public void ComparesMeasuredFirstLayAgeWeightAndEggWeightToKubRanges()
        {
            var hen = Hen();
            var result = new KubFirstLayBenchmarkAssessmentEngine().Assess(hen,
                new SimulationTime(21L * 7L * 24L), 1.35, 40,
                ChickenBiologyProfileFactory.Create());

            Assert.Equal(21, result.ObservedAgeWeeks);
            Assert.Equal(ChickenFirstLayBenchmarkStatus.WithinReference, result.AgeStatus);
            Assert.Equal(ChickenFirstLayBenchmarkStatus.WithinReference, result.BodyWeightStatus);
            Assert.Equal(ChickenFirstLayBenchmarkStatus.WithinReference, result.FirstEggWeightStatus);
            Assert.Equal(160, result.ReferenceAnnualEggCountMinimum);
            Assert.Equal(180, result.ReferenceAnnualEggCountMaximum);
            Assert.Equal(50, result.ReferenceAverageHenDayPercent);
            Assert.Equal(65, result.ReferencePeakHenDayMinimumPercent);
            Assert.Equal(70, result.ReferencePeakHenDayMaximumPercent);
            Assert.Equal(85, result.ReferenceDailyFeedMinimumGrams);
            Assert.Equal(90, result.ReferenceDailyFeedMaximumGrams);
        }

        [Theory]
        [InlineData(19, ChickenFirstLayBenchmarkStatus.BelowReference)]
        [InlineData(20, ChickenFirstLayBenchmarkStatus.WithinReference)]
        [InlineData(22, ChickenFirstLayBenchmarkStatus.WithinReference)]
        [InlineData(23, ChickenFirstLayBenchmarkStatus.AboveReference)]
        public void ClassifiesAgeBoundaryWeeks(long weeks, ChickenFirstLayBenchmarkStatus expected)
        {
            var result = new KubFirstLayBenchmarkAssessmentEngine().Assess(Hen(),
                new SimulationTime(weeks * 7L * 24L), 1.35, 40,
                ChickenBiologyProfileFactory.Create());
            Assert.Equal(expected, result.AgeStatus);
        }

        [Fact]
        public void SeparatelyClassifiesBodyAndEggWeight()
        {
            var result = new KubFirstLayBenchmarkAssessmentEngine().Assess(Hen(),
                new SimulationTime(21L * 7L * 24L), 1.1, 46,
                ChickenBiologyProfileFactory.Create());
            Assert.Equal(ChickenFirstLayBenchmarkStatus.BelowReference, result.BodyWeightStatus);
            Assert.Equal(ChickenFirstLayBenchmarkStatus.AboveReference, result.FirstEggWeightStatus);
        }

        [Fact]
        public void RejectsWrongBreedSexAndUnknownBirthTime()
        {
            var engine = new KubFirstLayBenchmarkAssessmentEngine();
            var profile = ChickenBiologyProfileFactory.Create();
            var time = new SimulationTime(21L * 7L * 24L);
            Assert.Throws<InvalidOperationException>(() => engine.Assess(Hen("cornish-cross"),
                time, 1.35, 40, profile));
            Assert.Throws<InvalidOperationException>(() => engine.Assess(Hen("kub-1", AnimalSex.Male),
                time, 1.35, 40, profile));
            Assert.Throws<ArgumentException>(() => engine.Assess(Hen("kub-1", AnimalSex.Female, false),
                time, 1.35, 40, profile));
        }
    }
}
