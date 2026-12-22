using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class CattleBreedingReadinessTests
    {
        [Fact]
        public void BeefHeiferMustReachConfiguredShareOfEstimatedMatureWeight()
        {
            var heifer = new AnimalIdentity(AnimalId.NewId(), "cattle", "Brahman", "farm-1",
                AnimalSex.Female, default);
            var underweight = new AnimalConditionSnapshot(heifer.Id, new SimulationTime(100),
                270, 3, 90, 95, 5);
            var ready = new AnimalConditionSnapshot(heifer.Id, new SimulationTime(100),
                300, 3, 90, 95, 5);
            var engine = new CattleBreedingReadinessEngine();

            var below = engine.AssessBeefHeifer(heifer, underweight, 500, 60);
            var meets = engine.AssessBeefHeifer(heifer, ready, 500, 60);

            Assert.False(below.IsReady);
            Assert.Equal(54d, below.MatureWeightPercent, 6);
            Assert.Equal(300d, below.TargetWeightKg, 6);
            Assert.True(meets.IsReady);
            Assert.Equal(60d, meets.MatureWeightPercent, 6);
        }

        [Fact]
        public void RejectsWrongAnimalSnapshotAndNonFemaleOrNonCattle()
        {
            var heifer = new AnimalIdentity(AnimalId.NewId(), "cattle", "Angus", "farm-1",
                AnimalSex.Female, default);
            var other = new AnimalConditionSnapshot(AnimalId.NewId(), default, 300, 3, 90, 90, 5);
            var engine = new CattleBreedingReadinessEngine();

            Assert.Throws<ArgumentException>(() => engine.AssessBeefHeifer(heifer, other, 500));
            var bull = new AnimalIdentity(AnimalId.NewId(), "cattle", "Angus", "farm-1",
                AnimalSex.Male, default);
            var bullCondition = new AnimalConditionSnapshot(bull.Id, default, 300, 3, 90, 90, 5);
            Assert.Throws<InvalidOperationException>(() => engine.AssessBeefHeifer(bull, bullCondition, 500));
        }
    }
}