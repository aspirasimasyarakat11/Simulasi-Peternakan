using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class CattleBodyConditionAssessmentEngineTests
    {
        private static AnimalIdentity Cow(string breed = "bali", AnimalSex sex = AnimalSex.Female) =>
            new AnimalIdentity(AnimalId.NewId(), "cattle", breed, "farm-1",
                sex, new SimulationTime(100));

        [Theory]
        [InlineData(4.5, CattleBodyConditionStatus.BelowTarget)]
        [InlineData(5.0, CattleBodyConditionStatus.WithinTarget)]
        [InlineData(5.5, CattleBodyConditionStatus.WithinTarget)]
        [InlineData(6.0, CattleBodyConditionStatus.WithinTarget)]
        [InlineData(6.5, CattleBodyConditionStatus.AboveTarget)]
        public void UsesBeefCattleNinePointScaleAndCalvingTarget(double score,
            CattleBodyConditionStatus expected)
        {
            var result = new CattleBodyConditionAssessmentEngine().AssessBeefCow(
                Cow(), score, CattleBeefBiologyProfileFactory.Create());

            Assert.Equal(CattleBodyConditionScale.BeefOneToNine, result.Scale);
            Assert.Equal(expected, result.Status);
            Assert.Equal(1, result.ScaleMinimum);
            Assert.Equal(9, result.ScaleMaximum);
            Assert.Equal(5, result.TargetMinimum);
            Assert.Equal(6, result.TargetMaximum);
        }

        [Theory]
        [InlineData(2.25, CattleBodyConditionStatus.BelowTarget)]
        [InlineData(2.5, CattleBodyConditionStatus.WithinTarget)]
        [InlineData(2.75, CattleBodyConditionStatus.WithinTarget)]
        [InlineData(3.0, CattleBodyConditionStatus.WithinTarget)]
        [InlineData(3.25, CattleBodyConditionStatus.AboveTarget)]
        public void UsesDairyCattleFivePointScaleAndLactationTarget(double score,
            CattleBodyConditionStatus expected)
        {
            var result = new CattleBodyConditionAssessmentEngine().AssessLactatingDairyCow(
                Cow("holstein"), score, CattleDairyBiologyProfileFactory.Create());

            Assert.Equal(CattleBodyConditionScale.DairyOneToFive, result.Scale);
            Assert.Equal(expected, result.Status);
            Assert.Equal(1, result.ScaleMinimum);
            Assert.Equal(5, result.ScaleMaximum);
            Assert.Equal(2.5, result.TargetMinimum);
            Assert.Equal(3.0, result.TargetMaximum);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(9.1)]
        public void RejectsOutOfRangeBeefScores(double score)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new CattleBodyConditionAssessmentEngine().AssessBeefCow(
                    Cow(), score, CattleBeefBiologyProfileFactory.Create()));
        }

        [Fact]
        public void RejectsNonFiniteBeefScores()
        {
            var engine = new CattleBodyConditionAssessmentEngine();
            var profile = CattleBeefBiologyProfileFactory.Create();
            Assert.Throws<ArgumentOutOfRangeException>(() => engine.AssessBeefCow(Cow(), double.NaN, profile));
            Assert.Throws<ArgumentOutOfRangeException>(() => engine.AssessBeefCow(Cow(), double.PositiveInfinity, profile));
        }

        [Fact]
        public void RejectsWrongSexSpeciesAndCrossedProfiles()
        {
            var engine = new CattleBodyConditionAssessmentEngine();
            var beef = CattleBeefBiologyProfileFactory.Create();
            var dairy = CattleDairyBiologyProfileFactory.Create();

            Assert.Throws<InvalidOperationException>(() => engine.AssessBeefCow(
                Cow("bali", AnimalSex.Male), 5, beef));
            Assert.Throws<InvalidOperationException>(() => engine.AssessLactatingDairyCow(
                new AnimalIdentity(AnimalId.NewId(), "goat", "kacang", "farm-1",
                    AnimalSex.Female, new SimulationTime(100)), 2.75, dairy));
            Assert.Throws<InvalidOperationException>(() => engine.AssessBeefCow(Cow("holstein"), 5, dairy));
            Assert.Throws<InvalidOperationException>(() => engine.AssessLactatingDairyCow(Cow("bali"), 2.75, beef));
        }
    }
}
