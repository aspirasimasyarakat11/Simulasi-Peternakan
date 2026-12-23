using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class DairyDryPeriodAssessmentEngineTests
    {
        private static AnimalIdentity Cow(AnimalSex sex = AnimalSex.Female) =>
            new AnimalIdentity(AnimalId.NewId(), "cattle", "holstein", "farm-1",
                sex, new SimulationTime(100));

        [Theory]
        [InlineData(90, DairyDryPeriodReadiness.TooEarlyForReferenceWindow)]
        [InlineData(60, DairyDryPeriodReadiness.WithinReferenceWindow)]
        [InlineData(45, DairyDryPeriodReadiness.WithinReferenceWindow)]
        [InlineData(44, DairyDryPeriodReadiness.ShorterThanReferenceWindow)]
        [InlineData(1, DairyDryPeriodReadiness.ShorterThanReferenceWindow)]
        public void ClassifiesExpectedDryPeriodWindow(long daysUntilCalving,
            DairyDryPeriodReadiness expected)
        {
            var now = new SimulationTime(1000);
            var calving = now.AddHours(daysUntilCalving * 24);
            var result = new DairyDryPeriodAssessmentEngine().Assess(Cow(),
                calving, now, CattleDairyBiologyProfileFactory.Create());

            Assert.Equal(daysUntilCalving, result.DaysUntilExpectedCalving);
            Assert.Equal(expected, result.Readiness);
            Assert.Equal(45, result.ReferenceMinimumDays);
            Assert.Equal(60, result.ReferenceMaximumDays);
        }

        [Fact]
        public void FlagsAnAlreadyPassedExpectedCalvingDate()
        {
            var now = new SimulationTime(1000);
            var result = new DairyDryPeriodAssessmentEngine().Assess(Cow(),
                new SimulationTime(999), now, CattleDairyBiologyProfileFactory.Create());

            Assert.Equal(DairyDryPeriodReadiness.ExpectedCalvingDatePassed, result.Readiness);
        }

        [Fact]
        public void RejectsMaleAndNonCattleAnimals()
        {
            var now = new SimulationTime(1000);
            var engine = new DairyDryPeriodAssessmentEngine();
            var profile = CattleDairyBiologyProfileFactory.Create();

            Assert.Throws<InvalidOperationException>(() => engine.Assess(Cow(AnimalSex.Male),
                now.AddHours(45 * 24), now, profile));
            Assert.Throws<InvalidOperationException>(() => engine.Assess(
                new AnimalIdentity(AnimalId.NewId(), "goat", "kacang", "farm-1",
                    AnimalSex.Female, now), now.AddHours(45 * 24), now, profile));
        }

        [Fact]
        public void RejectsProfileWithoutDryPeriodReferences()
        {
            var now = new SimulationTime(1000);
            Assert.Throws<InvalidOperationException>(() => new DairyDryPeriodAssessmentEngine().Assess(
                Cow(), now.AddHours(45 * 24), now, CattleBeefBiologyProfileFactory.Create()));
        }
    }
}
