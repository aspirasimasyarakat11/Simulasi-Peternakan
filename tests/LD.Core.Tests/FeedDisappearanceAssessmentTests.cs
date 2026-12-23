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
        public void UsesAnimalTimeAndRationFromImmutableOfferedFeedEvent()
        {
            var inventory = new FeedInventory();
            var hay = new FeedIngredient("hay", 0.9, 8, 100, 250, 5, 3, 2m);
            inventory.Receive("hay", 2);
            var finance = new FarmFinanceLedger("IDR", 100, new SimulationTime(0));
            var offeredEvent = new IndividualFeedConsumptionService().RecordFeeding(
                "animal-event", new SimulationTime(48),
                new[] { new RationLine(hay, 2) }, inventory, finance, "feed-event-48");

            var result = new FeedDisappearanceAssessmentEngine().Assess(offeredEvent,
                new[] { new FeedDisappearanceMeasurement(0, 0.5, 0.25, true) });

            Assert.Equal("animal-event", result.AnimalId);
            Assert.Equal(new SimulationTime(48), result.RecordedAt);
            Assert.Equal(2, result.TotalOfferedKgAsFed, 6);
            Assert.Equal(1.25, result.TotalApparentDisappearanceKgAsFed, 6);
        }

        [Fact]
        public void UsesEveryIngredientAndQuantityFromTheOfferedEventSnapshot()
        {
            var inventory = new FeedInventory();
            var hay = new FeedIngredient("hay", 0.9, 8, 100, 250, 5, 3, 2m);
            var grain = new FeedIngredient("grain", 0.88, 12, 140, 80, 2, 4, 4m);
            inventory.Receive("hay", 2);
            inventory.Receive("grain", 1);
            var finance = new FarmFinanceLedger("IDR", 100, new SimulationTime(0));
            var offeredEvent = new IndividualFeedConsumptionService().RecordFeeding(
                "animal-mixed", new SimulationTime(72),
                new[] { new RationLine(hay, 1.5), new RationLine(grain, 0.75) },
                inventory, finance, "feed-event-mixed-72");

            var result = new FeedDisappearanceAssessmentEngine().Assess(offeredEvent,
                new[]
                {
                    new FeedDisappearanceMeasurement(0, 0.25, 0.1, true),
                    new FeedDisappearanceMeasurement(1, 0.1, 0.05, true)
                });

            Assert.Equal("animal-mixed", result.AnimalId);
            Assert.Equal(new SimulationTime(72), result.RecordedAt);
            Assert.Equal(2, result.Lines.Count);
            Assert.Equal("hay", result.Lines[0].IngredientId);
            Assert.Equal(1.5, result.Lines[0].OfferedKgAsFed, 6);
            Assert.Equal(1.15, result.Lines[0].ApparentDisappearanceKgAsFed, 6);
            Assert.Equal("grain", result.Lines[1].IngredientId);
            Assert.Equal(0.75, result.Lines[1].OfferedKgAsFed, 6);
            Assert.Equal(0.6, result.Lines[1].ApparentDisappearanceKgAsFed, 6);
            Assert.True(result.AllRefusalsAndSpillageMeasured);
        }

        [Fact]
        public void RejectsNullOfferedFeedEvent()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new FeedDisappearanceAssessmentEngine().Assess(null,
                    new[] { new FeedDisappearanceMeasurement(0, 0, 0, true) }));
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
