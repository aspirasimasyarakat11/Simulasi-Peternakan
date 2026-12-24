using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class GompertzGrowthReferenceComparisonEngineTests
    {
        [Fact]
        public void ComparesIndividualMuscovyWeightToSourcedPopulationModel()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "duck", "local-white-muscovy", "farm",
                AnimalSex.Male, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(50 * 24),
                1.0, 3, 90, 95, 5);

            var found = new GompertzGrowthReferenceComparisonEngine().TryCompare(identity, condition,
                LocalWhiteMuscovyGrowthReferenceFactory.Create(), out var comparison);

            Assert.True(found);
            Assert.Equal(50, comparison.AnimalAgeDays);
            Assert.Equal(0.95329, comparison.ExpectedPopulationWeightKg, 5);
            Assert.Equal(1.0, comparison.ActualWeightKg);
            Assert.Equal(1.0 - comparison.ExpectedPopulationWeightKg, comparison.DeviationKg, 6);
            Assert.Equal((1.0 - comparison.ExpectedPopulationWeightKg) /
                comparison.ExpectedPopulationWeightKg * 100, comparison.DeviationPercent, 6);
            Assert.Equal("Unsexed population", comparison.SexScope);
            Assert.Equal(BiologicalEvidenceGrade.PeerReviewed, comparison.EvidenceGrade);
            Assert.Equal("https://doi.org/10.14334/jitv.v22i2.1615", comparison.SourceUri);
        }

        [Fact]
        public void UnsexedPopulationReferenceCanCompareMaleFemaleOrUnknownAnimals()
        {
            foreach (var sex in new[] { AnimalSex.Male, AnimalSex.Female, AnimalSex.Unknown })
            {
                var identity = new AnimalIdentity(AnimalId.NewId(), "duck", "local-white-muscovy", "farm",
                    sex, new SimulationTime(0));
                var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(50 * 24),
                    1.0, 3, 90, 95, 5);

                Assert.True(new GompertzGrowthReferenceComparisonEngine().TryCompare(identity, condition,
                    LocalWhiteMuscovyGrowthReferenceFactory.Create(), out _));
            }
        }

        [Fact]
        public void DoesNotCompareDifferentBreedOrUnsupportedAge()
        {
            var reference = LocalWhiteMuscovyGrowthReferenceFactory.Create();
            var engine = new GompertzGrowthReferenceComparisonEngine();
            var wrongBreed = new AnimalIdentity(AnimalId.NewId(), "duck", "pekin", "farm",
                AnimalSex.Unknown, new SimulationTime(0));
            var wrongBreedCondition = new AnimalConditionSnapshot(wrongBreed.Id, new SimulationTime(50 * 24),
                2, 3, 90, 95, 5);
            Assert.False(engine.TryCompare(wrongBreed, wrongBreedCondition, reference, out _));

            var identity = new AnimalIdentity(AnimalId.NewId(), "duck", "local-white-muscovy", "farm",
                AnimalSex.Unknown, new SimulationTime(0));
            var lateCondition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(113 * 24),
                2.2, 3, 90, 95, 5);
            Assert.False(engine.TryCompare(identity, lateCondition, reference, out _));
        }

        [Fact]
        public void DoesNotCompareWhenBirthTimeIsUnknown()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "duck", "local-white-muscovy", "farm",
                AnimalSex.Unknown, new SimulationTime(0), birthTimeKnown: false);
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(50 * 24),
                1, 3, 90, 95, 5);

            Assert.False(new GompertzGrowthReferenceComparisonEngine().TryCompare(identity, condition,
                LocalWhiteMuscovyGrowthReferenceFactory.Create(), out _));
        }

        [Fact]
        public void RejectsConditionSnapshotFromAnotherAnimal()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "duck", "local-white-muscovy", "farm",
                AnimalSex.Unknown, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(AnimalId.NewId(), new SimulationTime(50 * 24),
                1, 3, 90, 95, 5);

            Assert.Throws<InvalidOperationException>(() =>
                new GompertzGrowthReferenceComparisonEngine().TryCompare(identity, condition,
                    LocalWhiteMuscovyGrowthReferenceFactory.Create(), out _));
        }
    }
}
