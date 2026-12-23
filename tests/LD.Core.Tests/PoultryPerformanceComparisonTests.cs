using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class PoultryPerformanceComparisonTests
    {
        [Fact]
        public void RossBroilerComparisonCarriesDailyFeedAndFcrReferenceWithoutInferringThem()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "chicken", "ross-308", "farm",
                AnimalSex.Unknown, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(28 * 24),
                1.70, 3, 90, 95, 5);
            var reference = Ross308BroilerPerformanceFactory.CreateAsHatched();

            var found = new PoultryPerformanceComparisonEngine().TryCompare(
                identity, condition, reference, out var comparison);

            Assert.True(found);
            Assert.Equal(28, comparison.AgeDays);
            Assert.Equal(1.70, comparison.ObservedWeightKg, 6);
            Assert.Equal(1.616, comparison.ReferenceWeightKg, 6);
            Assert.Equal(0.084, comparison.DeviationKg, 6);
            Assert.Equal(0.145, comparison.ReferenceDailyFeedIntakeKg.Value, 6);
            Assert.Equal(2.051, comparison.ReferenceCumulativeFeedIntakeKg.Value, 6);
            Assert.Equal(1.269, comparison.ReferenceFeedConversionRatio.Value, 6);
            Assert.False(comparison.WithinPublishedWeightRange);
            Assert.Equal(reference.SourceUri, comparison.SourceUri);
            Assert.Equal(BiologicalEvidenceGrade.IndustryReference, comparison.EvidenceGrade);
        }

        [Fact]
        public void PekinDuckComparisonPreservesSeasonalRangeAtExactReportedAge()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "duck", "pekin", "farm",
                AnimalSex.Unknown, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(32 * 24),
                2.40, 3, 90, 95, 5);
            var reference = PekinDuckGrowthReferenceFactory.Create();

            var found = new PoultryPerformanceComparisonEngine().TryCompare(
                identity, condition, reference, out var comparison);

            Assert.True(found);
            Assert.Equal(32, comparison.AgeDays);
            Assert.Equal(2.4525, comparison.ReferenceWeightKg, 6);
            Assert.Equal(2.35, comparison.ReferenceMinimumWeightKg, 6);
            Assert.Equal(2.50, comparison.ReferenceMaximumWeightKg, 6);
            Assert.True(comparison.WithinPublishedWeightRange);
            Assert.Null(comparison.ReferenceDailyFeedIntakeKg);
            Assert.Null(comparison.ReferenceFeedConversionRatio);
        }

        [Fact]
        public void ComparisonRejectsWrongBreedAndUnsupportedAgeWithoutInterpolation()
        {
            var identity = new AnimalIdentity(AnimalId.NewId(), "duck", "alabio", "farm",
                AnimalSex.Unknown, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(identity.Id, new SimulationTime(32 * 24),
                1.80, 3, 90, 95, 5);
            var engine = new PoultryPerformanceComparisonEngine();

            Assert.False(engine.TryCompare(identity, condition,
                PekinDuckGrowthReferenceFactory.Create(), out var wrongBreed));
            Assert.Null(wrongBreed);

            var pekin = new AnimalIdentity(AnimalId.NewId(), "duck", "pekin", "farm",
                AnimalSex.Unknown, new SimulationTime(0));
            var unsupported = new AnimalConditionSnapshot(pekin.Id, new SimulationTime(33 * 24),
                2.60, 3, 90, 95, 5);
            Assert.False(engine.TryCompare(pekin, unsupported,
                PekinDuckGrowthReferenceFactory.Create(), out var missingAge));
            Assert.Null(missingAge);
        }

        [Fact]
        public void ComparisonRequiresKnownBirthTimeAndMatchingAnimalIdentity()
        {
            var reference = Ross308BroilerPerformanceFactory.CreateAsHatched();
            var unknownAge = new AnimalIdentity(AnimalId.NewId(), "chicken", "ross-308", "farm",
                AnimalSex.Unknown, new SimulationTime(0), birthTimeKnown: false);
            var condition = new AnimalConditionSnapshot(unknownAge.Id, new SimulationTime(7 * 24),
                0.22, 3, 90, 95, 5);

            Assert.False(new PoultryPerformanceComparisonEngine().TryCompare(
                unknownAge, condition, reference, out var comparison));
            Assert.Null(comparison);

            var knownAge = new AnimalIdentity(AnimalId.NewId(), "chicken", "ross-308", "farm",
                AnimalSex.Unknown, new SimulationTime(0));
            Assert.Throws<InvalidOperationException>(() =>
                new PoultryPerformanceComparisonEngine().TryCompare(knownAge, condition,
                    reference, out _));
        }

        [Fact]
        public void SexSpecificReferenceDoesNotAcceptOppositeOrUnknownSex()
        {
            var reference = new PoultryPerformanceReference("chicken", "test-line", "Female",
                new[] { new PoultryPerformancePoint(0, 0.04, null, null, null) },
                "Test reference", "https://example.org/poultry", "Test publisher",
                "Female test population.", BiologicalEvidenceGrade.Preliminary);
            var male = new AnimalIdentity(AnimalId.NewId(), "chicken", "test-line", "farm",
                AnimalSex.Male, new SimulationTime(0));
            var unknown = new AnimalIdentity(AnimalId.NewId(), "chicken", "test-line", "farm",
                AnimalSex.Unknown, new SimulationTime(0));

            var engine = new PoultryPerformanceComparisonEngine();
            var maleCondition = new AnimalConditionSnapshot(male.Id, new SimulationTime(0),
                0.04, 3, 90, 95, 5);
            var unknownCondition = new AnimalConditionSnapshot(unknown.Id, new SimulationTime(0),
                0.04, 3, 90, 95, 5);

            Assert.False(engine.TryCompare(male, maleCondition, reference, out _));
            Assert.False(engine.TryCompare(unknown, unknownCondition, reference, out _));
        }
    }
}
