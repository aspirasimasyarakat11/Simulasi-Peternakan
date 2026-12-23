using System;
using System.Collections.Generic;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class KubHenDayProductionAssessmentTests
    {
        private static AnimalIdentity Hen(int n) =>
            new AnimalIdentity(new AnimalId(Guid.Parse($"00000000-0000-0000-0000-{n:000000000000}")),
                "chicken", "kub-1", "farm-1", AnimalSex.Female, new SimulationTime(0));

        private static AnimalProductionRecord Egg(AnimalId henId, long hour, double quantity = 1,
            ProductionOutputType type = ProductionOutputType.Egg, string unit = "egg") =>
            new AnimalProductionRecord(henId, new SimulationTime(hour), type, quantity, unit);

        [Fact]
        public void CalculatesHenDayPercentFromMeasuredEggsAndObservedHenDays()
        {
            var hen1 = Hen(1);
            var hen2 = Hen(2);
            var records = new List<AnimalProductionRecord>();
            for (int i = 0; i < 25; i++)
                records.Add(Egg(i % 2 == 0 ? hen1.Id : hen2.Id, 24L * i));

            var result = new KubHenDayProductionAssessmentEngine().Assess(
                new[] { hen1, hen2 }, records, 50, new SimulationTime(0),
                new SimulationTime(24L * 25), ChickenBiologyProfileFactory.Create());

            Assert.Equal(2, result.FlockHenCount);
            Assert.Equal(25, result.PeriodDays);
            Assert.Equal(50, result.ObservedHenDays);
            Assert.Equal(25, result.EggRecordCount);
            Assert.Equal(25, result.EggsProduced);
            Assert.Equal(50, result.ActualHenDayPercent);
            Assert.Equal(44, result.ReferenceMinimumPercent);
            Assert.Equal(70, result.ReferenceMaximumPercent);
            Assert.Equal(50, result.ReferenceAveragePercent);
            Assert.Equal(ChickenFirstLayBenchmarkStatus.WithinReference, result.Status);
        }

        [Theory]
        [InlineData(20, ChickenFirstLayBenchmarkStatus.BelowReference)]
        [InlineData(50, ChickenFirstLayBenchmarkStatus.WithinReference)]
        [InlineData(80, ChickenFirstLayBenchmarkStatus.AboveReference)]
        public void ClassifiesMeasuredFlockOutputAgainstKubRange(double percent,
            ChickenFirstLayBenchmarkStatus expected)
        {
            var hen = Hen(3);
            var records = new List<AnimalProductionRecord>();
            for (int i = 0; i < (int)percent; i++)
                records.Add(Egg(hen.Id, 24L * (i % 30)));

            var result = new KubHenDayProductionAssessmentEngine().Assess(
                new[] { hen }, records, 100, new SimulationTime(0),
                new SimulationTime(24L * 100), ChickenBiologyProfileFactory.Create());
            Assert.Equal(expected, result.Status);
        }

        [Fact]
        public void IgnoresRecordsOutsideTheSelectedPeriod()
        {
            var hen = Hen(4);
            var records = new[]
            {
                Egg(hen.Id, 0),
                Egg(hen.Id, 24),
                Egg(hen.Id, 48),
                Egg(hen.Id, 72)
            };
            var result = new KubHenDayProductionAssessmentEngine().Assess(
                new[] { hen }, records, 2, new SimulationTime(24),
                new SimulationTime(72), ChickenBiologyProfileFactory.Create());

            Assert.Equal(2, result.EggsProduced);
            Assert.Equal(100, result.ActualHenDayPercent);
        }

        [Fact]
        public void RejectsWrongFlockMembersForeignRecordsAndNonEggUnits()
        {
            var hen = Hen(5);
            var engine = new KubHenDayProductionAssessmentEngine();
            var profile = ChickenBiologyProfileFactory.Create();
            var start = new SimulationTime(0);
            var end = new SimulationTime(24);

            var wrongBreed = new AnimalIdentity(AnimalId.NewId(), "chicken", "white-leghorn",
                "farm-1", AnimalSex.Female, start);
            Assert.Throws<InvalidOperationException>(() => engine.Assess(
                new[] { wrongBreed }, Array.Empty<AnimalProductionRecord>(), 1, start, end, profile));

            Assert.Throws<InvalidOperationException>(() => engine.Assess(
                new[] { hen }, new[] { Egg(AnimalId.NewId(), 0) }, 1, start, end, profile));

            Assert.Throws<InvalidOperationException>(() => engine.Assess(
                new[] { hen }, new[] { Egg(hen.Id, 0, 1, ProductionOutputType.Milk, "litre") },
                1, start, end, profile));
        }

        [Fact]
        public void RejectsImpossibleExposureAndFractionalDayPeriod()
        {
            var hen = Hen(6);
            var engine = new KubHenDayProductionAssessmentEngine();
            var profile = ChickenBiologyProfileFactory.Create();
            Assert.Throws<ArgumentOutOfRangeException>(() => engine.Assess(
                new[] { hen }, Array.Empty<AnimalProductionRecord>(), 25,
                new SimulationTime(0), new SimulationTime(24), profile));
            Assert.Throws<ArgumentException>(() => engine.Assess(
                new[] { hen }, Array.Empty<AnimalProductionRecord>(), 1,
                new SimulationTime(0), new SimulationTime(25), profile));
        }
    }
}
