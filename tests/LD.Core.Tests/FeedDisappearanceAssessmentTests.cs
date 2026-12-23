using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class FeedDisappearanceAssessmentTests
    {
        [Fact]
        public void CalculatesApparentDisappearanceAndNutrientsFromMeasuredLosses()
        {
            var ration = new[]
            {
                new RationLine(new FeedIngredient("hay", 0.9, 8, 100, 250, 5, 3, 2m), 2.0)
            };
            var measurements = new[]
            {
                new FeedDisappearanceMeasurement(0, 0.5, 0.1, true)
            };

            var result = new FeedDisappearanceAssessmentEngine().Assess(
                " animal-1 ", new SimulationTime(120), ration, measurements);

            Assert.Equal("animal-1", result.AnimalId);
            Assert.Equal(2.0, result.TotalOfferedKgAsFed, 6);
            Assert.Equal(0.5, result.TotalRefusedKgAsFed, 6);
            Assert.Equal(0.1, result.TotalSpilledKgAsFed, 6);
            Assert.Equal(1.4, result.TotalApparentDisappearanceKgAsFed, 6);
            Assert.Equal(1.26, result.TotalApparentDryMatterDisappearanceKg, 6);
            Assert.Equal(126, result.TotalCrudeProteinInDisappearedFeedGrams, 6);
            Assert.Equal(10.08, result.TotalMetabolizableEnergyInDisappearedFeedMj, 6);
            Assert.True(result.AllRefusalsAndSpillageMeasured);
        }

        [Fact]
        public void IncompleteLossAccountingCannotBePresentedAsAnIntakeProxy()
        {
            var ration = new[] { new RationLine(new FeedIngredient("grain", 0.88, 12, 140, 80, 2, 4, 4m), 1) };
            var measurements = new[] { new FeedDisappearanceMeasurement(0, 0.1, 0, false) };

            var result = new FeedDisappearanceAssessmentEngine().Assess(
                "animal-2", new SimulationTime(24), ration, measurements);

            Assert.Equal(0.9, result.TotalApparentDisappearanceKgAsFed, 6);
            Assert.False(result.AllRefusalsAndSpillageMeasured);
        }

        [Fact]
        public void RejectsRefusalAndSpillageGreaterThanOffered()
        {
            var ration = new[] { new RationLine(new FeedIngredient("hay", 0.9, 8, 100, 250, 5, 3, 2m), 1) };

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new FeedDisappearanceAssessmentEngine().Assess("animal", new SimulationTime(1), ration,
                    new[] { new FeedDisappearanceMeasurement(0, 0.8, 0.3, true) }));
        }

        [Fact]
        public void RequiresOneMeasurementPerRationLine()
        {
            var ration = new[]
            {
                new RationLine(new FeedIngredient("hay", 0.9, 8, 100, 250, 5, 3, 2m), 1),
                new RationLine(new FeedIngredient("grain", 0.88, 12, 140, 80, 2, 4, 4m), 1)
            };

            Assert.Throws<ArgumentException>(() =>
                new FeedDisappearanceAssessmentEngine().Assess("animal", new SimulationTime(1), ration,
                    new[] { new FeedDisappearanceMeasurement(0, 0, 0, true) }));
        }

        [Fact]
        public void RejectsDuplicateMeasurementsForSameRationLine()
        {
            var ration = new[] { new RationLine(new FeedIngredient("hay", 0.9, 8, 100, 250, 5, 3, 2m), 1) };

            Assert.Throws<ArgumentException>(() =>
                new FeedDisappearanceAssessmentEngine().Assess("animal", new SimulationTime(1), ration,
                    new[]
                    {
                        new FeedDisappearanceMeasurement(0, 0, 0, true),
                        new FeedDisappearanceMeasurement(0, 0, 0, true)
                    }));
        }

        [Fact]
        public void RejectsUnknownRationLineMeasurement()
        {
            var ration = new[] { new RationLine(new FeedIngredient("hay", 0.9, 8, 100, 250, 5, 3, 2m), 1) };

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new FeedDisappearanceAssessmentEngine().Assess("animal", new SimulationTime(1), ration,
                    new[] { new FeedDisappearanceMeasurement(1, 0, 0, true) }));
        }

        [Fact]
        public void RejectsNonFiniteMeasurements()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new FeedDisappearanceMeasurement(0, double.NaN, 0, true));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new FeedDisappearanceMeasurement(0, 0, double.PositiveInfinity, true));
        }
    }
}
