using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class CattlePostpartumEstrusAssessmentEngineTests
    {
        [Theory]
        [InlineData(15, CattlePostpartumEstrusWindow.BeforeReferenceWindow)]
        [InlineData(45, CattlePostpartumEstrusWindow.WithinReferenceWindow)]
        [InlineData(90, CattlePostpartumEstrusWindow.WithinReferenceWindow)]
        [InlineData(91, CattlePostpartumEstrusWindow.BeyondReferenceWindow)]
        public void ClassifiesBeefCowPostpartumReferenceWindow(long days,
            CattlePostpartumEstrusWindow expected)
        {
            var calving = new SimulationTime(100);
            var now = calving.AddHours(days * 24);
            var result = new CattlePostpartumEstrusAssessmentEngine().Assess(
                calving, now, CattleBeefBiologyProfileFactory.Create());

            Assert.Equal(days, result.DaysPostpartum);
            Assert.Equal(expected, result.Window);
            Assert.Equal(16, result.ReferenceMinimumDays);
            Assert.Equal(45, result.ReferenceAverageDays);
            Assert.Equal(90, result.ReferenceMaximumDays);
        }

        [Fact]
        public void RejectsPreCalvingAssessmentAndNonCattleProfile()
        {
            var calving = new SimulationTime(100);
            var engine = new CattlePostpartumEstrusAssessmentEngine();

            Assert.Throws<ArgumentException>(() => engine.Assess(calving,
                new SimulationTime(99), CattleBeefBiologyProfileFactory.Create()));
            Assert.Throws<InvalidOperationException>(() => engine.Assess(calving,
                calving, GoatBiologyProfileFactory.Create()));
        }
    }
}