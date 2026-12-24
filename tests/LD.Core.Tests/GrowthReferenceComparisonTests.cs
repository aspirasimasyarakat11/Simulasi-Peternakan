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
        public void ComparesNorthInsanaPigAgainstMixedSexAgeBandReference()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "pig", "north-insana-local", "farm",
                AnimalSex.Male, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(90 * 24),
                5.2, 3, 90, 95, 5);

            var found = new GrowthReferenceComparisonEngine().TryCompare(identity, condition,
                NorthInsanaLocalPigGrowthReferenceFactory.Create(), out var comparison);

            Assert.True(found);
            Assert.Equal(90, comparison.AnimalAgeDays);
            Assert.Equal(4.34, comparison.MeanWeightKg);
            Assert.Equal(0.86, comparison.DeviationKg, 6);
            Assert.Equal("Mixed sex; sex-specific results not reported", comparison.SexScope);
            Assert.Equal(1.62, comparison.StandardDeviationKg);
            Assert.Equal(0.86 / 1.62, comparison.ZScore.Value, 6);
        }

        [Theory]
        [InlineData(AnimalSex.Male, true)]
        [InlineData(AnimalSex.Female, false)]
        public void KUBGrowthReferenceDoesNotCrossApplySexSpecificBenchmarks(AnimalSex animalSex, bool expectedMatch)
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "chicken", "kub", "farm",
                animalSex, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(60 * 24),
                0.70, 3, 90, 95, 5);

            var found = new GrowthReferenceComparisonEngine().TryCompare(identity, condition,
                KubChickenGrowthReferenceFactory.Create(AnimalSex.Male), out var comparison);

            Assert.Equal(expectedMatch, found);
            if (expectedMatch)
            {
                Assert.Equal(0.650, comparison.MeanWeightKg);
                Assert.Equal("Male", comparison.SexScope);
            }
            else
            {
                Assert.Null(comparison);
            }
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
