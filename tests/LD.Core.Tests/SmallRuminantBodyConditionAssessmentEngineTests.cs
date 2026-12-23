using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SmallRuminantBodyConditionAssessmentEngineTests
    {
        private static AnimalIdentity Animal(string species, AnimalSex sex) =>
            new AnimalIdentity(AnimalId.NewId(), species, "local", "farm-1", sex, new SimulationTime(100));

        [Theory]
        [InlineData("goat", 2.0, SmallRuminantBodyConditionStatus.BelowTarget)]
        [InlineData("goat", 2.5, SmallRuminantBodyConditionStatus.WithinTarget)]
        [InlineData("goat", 3.5, SmallRuminantBodyConditionStatus.WithinTarget)]
        [InlineData("goat", 4.0, SmallRuminantBodyConditionStatus.AboveTarget)]
        [InlineData("sheep", 2.0, SmallRuminantBodyConditionStatus.BelowTarget)]
        [InlineData("sheep", 3.0, SmallRuminantBodyConditionStatus.WithinTarget)]
        [InlineData("sheep", 4.0, SmallRuminantBodyConditionStatus.AboveTarget)]
        public void AssessesFemalePreBreedingTargetsBySpecies(string species, double score,
            SmallRuminantBodyConditionStatus expected)
        {
            var animal = Animal(species, AnimalSex.Female);
            var profile = species == "goat" ? GoatBiologyProfileFactory.Create() : SheepBiologyProfileFactory.Create();
            var result = new SmallRuminantBodyConditionAssessmentEngine().Assess(animal, score,
                SmallRuminantBodyConditionStage.FemalePreBreeding, profile);

            Assert.Equal(animal.Id, result.AnimalId);
            Assert.Equal(species, result.SpeciesCode);
            Assert.Equal(expected, result.Status);
            Assert.Equal(1, result.ScaleMinimum);
            Assert.Equal(5, result.ScaleMaximum);
            Assert.Equal(2.5, result.TargetMinimum);
            Assert.Equal(3.5, result.TargetMaximum);
        }

        [Theory]
        [InlineData("goat", "kidding")]
        [InlineData("sheep", "lambing")]
        public void UsesHigherPreParturitionTarget(string species, string eventName)
        {
            var profile = species == "goat" ? GoatBiologyProfileFactory.Create() : SheepBiologyProfileFactory.Create();
            var result = new SmallRuminantBodyConditionAssessmentEngine().Assess(
                Animal(species, AnimalSex.Female), 3.0,
                SmallRuminantBodyConditionStage.FemalePreParturition, profile);

            Assert.Equal(3.0, result.TargetMinimum);
            Assert.Equal(3.5, result.TargetMaximum);
            Assert.Equal(SmallRuminantBodyConditionStatus.WithinTarget, result.Status);
            Assert.Contains(eventName, result.PopulationScope);
        }

        [Theory]
        [InlineData("goat")]
        [InlineData("sheep")]
        public void UsesMalePreBreedingTarget(string species)
        {
            var profile = species == "goat" ? GoatBiologyProfileFactory.Create() : SheepBiologyProfileFactory.Create();
            var result = new SmallRuminantBodyConditionAssessmentEngine().Assess(
                Animal(species, AnimalSex.Male), 3.5,
                SmallRuminantBodyConditionStage.MalePreBreeding, profile);

            Assert.Equal(3.0, result.TargetMinimum);
            Assert.Equal(3.5, result.TargetMaximum);
            Assert.Equal(SmallRuminantBodyConditionStatus.WithinTarget, result.Status);
        }

        [Theory]
        [InlineData(0.5)]
        [InlineData(1.25)]
        [InlineData(5.5)]
        public void RejectsScoresOutsideScaleOrNotOnHalfPointIncrement(double score)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new SmallRuminantBodyConditionAssessmentEngine().Assess(
                    Animal("goat", AnimalSex.Female), score,
                    SmallRuminantBodyConditionStage.FemalePreBreeding,
                    GoatBiologyProfileFactory.Create()));
        }

        [Fact]
        public void RejectsWrongSpeciesSexAndCrossedProfile()
        {
            var engine = new SmallRuminantBodyConditionAssessmentEngine();
            var goatProfile = GoatBiologyProfileFactory.Create();
            Assert.Throws<InvalidOperationException>(() => engine.Assess(
                Animal("goat", AnimalSex.Male), 3,
                SmallRuminantBodyConditionStage.FemalePreBreeding, goatProfile));
            Assert.Throws<InvalidOperationException>(() => engine.Assess(
                Animal("sheep", AnimalSex.Female), 3,
                SmallRuminantBodyConditionStage.FemalePreBreeding, goatProfile));
            Assert.Throws<InvalidOperationException>(() => engine.Assess(
                Animal("cattle", AnimalSex.Female), 3,
                SmallRuminantBodyConditionStage.FemalePreBreeding, goatProfile));
        }
    }
}
