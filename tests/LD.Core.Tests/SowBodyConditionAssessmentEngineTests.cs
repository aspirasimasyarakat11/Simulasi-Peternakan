using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SowBodyConditionAssessmentEngineTests
    {
        private static AnimalIdentity Sow(AnimalSex sex = AnimalSex.Female) =>
            new AnimalIdentity(AnimalId.NewId(), "pig", "commercial", "farm-1",
                sex, new SimulationTime(100));

        [Theory]
        [InlineData(2.0, SowBodyConditionStatus.BelowTarget)]
        [InlineData(2.5, SowBodyConditionStatus.WithinTarget)]
        [InlineData(3.0, SowBodyConditionStatus.WithinTarget)]
        [InlineData(3.5, SowBodyConditionStatus.AboveTarget)]
        public void AssessesBreedingTarget(double score, SowBodyConditionStatus expected)
        {
            var result = new SowBodyConditionAssessmentEngine().Assess(Sow(), score,
                SowBodyConditionStage.AtBreeding, PigBiologyProfileFactory.Create());

            Assert.Equal(expected, result.Status);
            Assert.Equal(2.5, result.TargetMinimum);
            Assert.Equal(3.0, result.TargetMaximum);
            Assert.Equal(1, result.ScaleMinimum);
            Assert.Equal(5, result.ScaleMaximum);
        }

        [Theory]
        [InlineData(SowBodyConditionStage.MidGestation)]
        [InlineData(SowBodyConditionStage.PreFarrowing)]
        public void UsesScoreThreeTargetForGestationStages(SowBodyConditionStage stage)
        {
            var result = new SowBodyConditionAssessmentEngine().Assess(Sow(), 3.0,
                stage, PigBiologyProfileFactory.Create());

            Assert.Equal(3.0, result.TargetMinimum);
            Assert.Equal(3.0, result.TargetMaximum);
            Assert.Equal(SowBodyConditionStatus.WithinTarget, result.Status);
        }

        [Theory]
        [InlineData(0.5)]
        [InlineData(1.25)]
        [InlineData(5.5)]
        public void RejectsInvalidScaleOrIncrements(double score)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new SowBodyConditionAssessmentEngine().Assess(Sow(), score,
                    SowBodyConditionStage.AtBreeding, PigBiologyProfileFactory.Create()));
        }

        [Fact]
        public void RejectsMaleAndNonPigAnimals()
        {
            var engine = new SowBodyConditionAssessmentEngine();
            var profile = PigBiologyProfileFactory.Create();
            Assert.Throws<InvalidOperationException>(() => engine.Assess(
                Sow(AnimalSex.Male), 3, SowBodyConditionStage.AtBreeding, profile));
            Assert.Throws<InvalidOperationException>(() => engine.Assess(
                new AnimalIdentity(AnimalId.NewId(), "goat", "local", "farm-1",
                    AnimalSex.Female, new SimulationTime(100)),
                3, SowBodyConditionStage.AtBreeding, profile));
        }
    }
}
