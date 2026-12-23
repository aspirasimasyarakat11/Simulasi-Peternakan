using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class HorseBodyConditionAssessmentTests
    {
        private static AnimalIdentity Horse(string species = "horse") =>
            new AnimalIdentity(AnimalId.NewId(), species, "thoroughbred", "farm-1",
                AnimalSex.Female, new SimulationTime(100));

        [Theory]
        [InlineData(4.5, HorseBodyConditionStatus.BelowReference)]
        [InlineData(5.0, HorseBodyConditionStatus.WithinReference)]
        [InlineData(5.5, HorseBodyConditionStatus.WithinReference)]
        [InlineData(6.0, HorseBodyConditionStatus.WithinReference)]
        [InlineData(6.5, HorseBodyConditionStatus.AboveReference)]
        public void UsesGeneralAdultFiveToSixReference(double score, HorseBodyConditionStatus expected)
        {
            var result = new HorseBodyConditionAssessmentEngine().Assess(
                Horse(), score, HorseBodyConditionStage.GeneralAdult,
                HorseBiologyProfileFactory.Create());

            Assert.Equal(expected, result.Status);
            Assert.Equal(1, result.ScaleMinimum);
            Assert.Equal(9, result.ScaleMaximum);
            Assert.Equal(5, result.ReferenceMinimum);
            Assert.Equal(6, result.ReferenceMaximum);
        }

        [Theory]
        [InlineData(3.5, HorseBodyConditionStatus.BelowReference)]
        [InlineData(4.0, HorseBodyConditionStatus.WithinReference)]
        [InlineData(4.5, HorseBodyConditionStatus.WithinReference)]
        [InlineData(5.0, HorseBodyConditionStatus.WithinReference)]
        [InlineData(5.5, HorseBodyConditionStatus.AboveReference)]
        public void UsesSeparateEnduranceAndFlatRacingReference(double score,
            HorseBodyConditionStatus expected)
        {
            var result = new HorseBodyConditionAssessmentEngine().Assess(
                Horse(), score, HorseBodyConditionStage.EnduranceOrFlatRacing,
                HorseBiologyProfileFactory.Create());

            Assert.Equal(expected, result.Status);
            Assert.Equal(4, result.ReferenceMinimum);
            Assert.Equal(5, result.ReferenceMaximum);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(9.1)]
        public void RejectsScoresOutsideHennekeScale(double score)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new HorseBodyConditionAssessmentEngine().Assess(
                    Horse(), score, HorseBodyConditionStage.GeneralAdult,
                    HorseBiologyProfileFactory.Create()));
        }

        [Fact]
        public void RejectsNonFiniteScores()
        {
            var engine = new HorseBodyConditionAssessmentEngine();
            var profile = HorseBiologyProfileFactory.Create();
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                engine.Assess(Horse(), double.NaN, HorseBodyConditionStage.GeneralAdult, profile));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                engine.Assess(Horse(), double.PositiveInfinity, HorseBodyConditionStage.GeneralAdult, profile));
        }

        [Fact]
        public void RejectsNonHorseIdentityAndInvalidStage()
        {
            var engine = new HorseBodyConditionAssessmentEngine();
            var profile = HorseBiologyProfileFactory.Create();
            Assert.Throws<InvalidOperationException>(() => engine.Assess(
                Horse("goat"), 5, HorseBodyConditionStage.GeneralAdult, profile));
            Assert.Throws<ArgumentOutOfRangeException>(() => engine.Assess(
                Horse(), 5, (HorseBodyConditionStage)99, profile));
        }
    }
}
