using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class CattleEstrousCycleAssessmentEngineTests
    {
        private static AnimalIdentity Cow(AnimalSex sex = AnimalSex.Female) =>
            new AnimalIdentity(AnimalId.NewId(), "cattle", "bali", "farm-1",
                sex, new SimulationTime(100));

        [Theory]
        [InlineData(16, CattleEstrousCycleWindow.BeforeReferenceWindow)]
        [InlineData(17, CattleEstrousCycleWindow.WithinReferenceWindow)]
        [InlineData(21, CattleEstrousCycleWindow.WithinReferenceWindow)]
        [InlineData(24, CattleEstrousCycleWindow.WithinReferenceWindow)]
        [InlineData(25, CattleEstrousCycleWindow.BeyondReferenceWindow)]
        public void ClassifiesTimeSinceObservedEstrusAgainstSourcedBeefReference(
            long days, CattleEstrousCycleWindow expected)
        {
            var observed = new SimulationTime(1000);
            var result = new CattleEstrousCycleAssessmentEngine().Assess(Cow(),
                observed, observed.AddHours(days * 24), CattleBeefBiologyProfileFactory.Create());

            Assert.Equal(days, result.DaysSinceObservedEstrus);
            Assert.Equal(expected, result.Window);
            Assert.Equal(17, result.ReferenceMinimumDays);
            Assert.Equal(21, result.ReferenceAverageDays);
            Assert.Equal(24, result.ReferenceMaximumDays);
        }

        [Fact]
        public void RejectsFutureObservationAndNonFemaleOrNonCattle()
        {
            var observed = new SimulationTime(1000);
            var engine = new CattleEstrousCycleAssessmentEngine();
            var profile = CattleBeefBiologyProfileFactory.Create();

            Assert.Throws<ArgumentException>(() => engine.Assess(Cow(), observed,
                new SimulationTime(999), profile));
            Assert.Throws<InvalidOperationException>(() => engine.Assess(Cow(AnimalSex.Male),
                observed, observed, profile));
            Assert.Throws<InvalidOperationException>(() => engine.Assess(
                new AnimalIdentity(AnimalId.NewId(), "goat", "kacang", "farm-1",
                    AnimalSex.Female, observed), observed, observed, profile));
        }

        [Fact]
        public void RequiresBeefEstrousCycleReferences()
        {
            var observed = new SimulationTime(1000);
            Assert.Throws<InvalidOperationException>(() => new CattleEstrousCycleAssessmentEngine().Assess(
                Cow(), observed, observed, CattleDairyBiologyProfileFactory.Create()));
        }
    }
}
