using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class GrowthReferenceComparisonTests
    {
        [Fact]
        public void ComparesIndividualWeightToMatchingKacangMaleAgeBandAndCarriesSource()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "goat", "kacang", "farm",
                AnimalSex.Male, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(90 * 24),
                8.0, 3, 90, 95, 5);
            var reference = KacangGoatGrowthReferenceFactory.Create(AnimalSex.Male);

            var found = new GrowthReferenceComparisonEngine().TryCompare(
                identity, condition, reference, out var comparison);

            Assert.True(found);
            Assert.Equal(90, comparison.AnimalAgeDays);
            Assert.Equal(6.69, comparison.MeanWeightKg, 6);
            Assert.Equal(1.31, comparison.DeviationKg, 6);
            Assert.Equal(1.31 / 6.69 * 100, comparison.DeviationPercent, 6);
            Assert.Equal(1.38, comparison.StandardDeviationKg);
            Assert.Equal(1.31 / 1.38, comparison.ZScore.Value, 6);
            Assert.Equal(reference.SourceUri, comparison.SourceUri);
            Assert.Equal(reference.PopulationScope, comparison.PopulationScope);
        }

        [Fact]
        public void DoesNotCompareAgainstAnotherSexSpecificReference()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "goat", "kacang", "farm",
                AnimalSex.Male, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(90 * 24),
                8, 3, 90, 95, 5);

            var found = new GrowthReferenceComparisonEngine().TryCompare(identity, condition,
                KacangGoatGrowthReferenceFactory.Create(AnimalSex.Female), out var comparison);

            Assert.False(found);
            Assert.Null(comparison);
        }

        [Fact]
        public void DoesNotCompareDifferentBreedOrUnsupportedAge()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "goat", "boer", "farm",
                AnimalSex.Male, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(90 * 24),
                25, 3, 90, 95, 5);
            var engine = new GrowthReferenceComparisonEngine();

            Assert.False(engine.TryCompare(identity, condition,
                KacangGoatGrowthReferenceFactory.Create(AnimalSex.Male), out _));

            var kacang = new AnimalIdentity(AnimalId.NewId(), "goat", "kacang", "farm",
                AnimalSex.Male, new SimulationTime(0));
            var unsupportedAge = new AnimalConditionSnapshot(kacang.Id, new SimulationTime(180 * 24),
                10, 3, 90, 95, 5);
            Assert.False(engine.TryCompare(kacang, unsupportedAge,
                KacangGoatGrowthReferenceFactory.Create(AnimalSex.Male), out _));
        }

        [Fact]
        public void PopulationReferenceCanBeUsedWithoutInventingSexSpecificScope()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "sheep", "garut", "farm",
                AnimalSex.Unknown, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(180 * 24),
                18, 3, 90, 95, 5);

            var found = new GrowthReferenceComparisonEngine().TryCompare(identity, condition,
                GarutSheepGrowthReferenceFactory.Create(), out var comparison);

            Assert.True(found);
            Assert.Equal("Population; sex not separately specified", comparison.SexScope);
            Assert.Null(comparison.StandardDeviationKg);
            Assert.Null(comparison.ZScore);
        }

        [Fact]
        public void RossAsHatchedReferenceAcceptsUnknownSexAndUsesExactDailyWeight()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "chicken", "ross-308", "farm",
                AnimalSex.Unknown, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(28 * 24),
                1.70, 3, 90, 95, 5);

            var found = new GrowthReferenceComparisonEngine().TryCompare(identity, condition,
                Ross308GrowthReferenceFactory.CreateAsHatched(), out var comparison);

            Assert.True(found);
            Assert.Equal(28, comparison.AnimalAgeDays);
            Assert.Equal(1.616, comparison.MeanWeightKg);
            Assert.Equal("As-hatched; mixed-sex reference", comparison.SexScope);
        }

        [Fact]
        public void PekinSeasonalPopulationReferenceAcceptsUnknownSexWithoutInterpolation()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "duck", "pekin", "farm",
                AnimalSex.Unknown, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(32 * 24),
                2.50, 3, 90, 95, 5);

            var found = new GrowthReferenceComparisonEngine().TryCompare(identity, condition,
                PekinDuckGrowthReferenceFactory.CreateSummer(), out var comparison);

            Assert.True(found);
            Assert.Equal(32, comparison.AnimalAgeDays);
            Assert.Equal(2.35, comparison.MeanWeightKg);
            Assert.Contains("Summer seasonal mean", comparison.SexScope);
        }

        [Fact]
        public void RejectsConditionForDifferentAnimal()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "horse", "thoroughbred", "farm",
                AnimalSex.Male, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(AnimalId.NewId(), new SimulationTime(183 * 24),
                250, 3, 90, 95, 5);

            Assert.Throws<System.InvalidOperationException>(() =>
                new GrowthReferenceComparisonEngine().TryCompare(identity, condition,
                    ThoroughbredGrowthReferenceFactory.Create(AnimalSex.Male), out _));
        }
        [Fact]
        public void DoesNotCompareGrowthWhenBirthTimeIsUnknown()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "goat", "kacang", "farm",
                AnimalSex.Male, new SimulationTime(0), birthTimeKnown: false);
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(90 * 24),
                8.0, 3, 90, 95, 5);

            var found = new GrowthReferenceComparisonEngine().TryCompare(identity, condition,
                KacangGoatGrowthReferenceFactory.Create(AnimalSex.Male), out var comparison);

            Assert.False(found);
            Assert.Null(comparison);
        }
    }
}
