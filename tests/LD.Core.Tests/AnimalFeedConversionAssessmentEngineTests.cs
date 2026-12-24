using System;
using System.Collections.Generic;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalFeedConversionAssessmentEngineTests
    {
        private static FeedConsumptionRecord Record(AnimalId animalId, SimulationTime at,
            double quantityKg, string reference)
        {
            var inventory = new FeedInventory();
            inventory.Receive("hay", quantityKg + 1);
            var finances = new FarmFinanceLedger("IDR", 1000m, new SimulationTime(0));
            var hay = new FeedIngredient("hay", 0.9, 8, 100, 300, 5, 2, 2m);
            return new IndividualFeedConsumptionService().RecordFeeding(animalId.ToString(),
                at, new[] { new RationLine(hay, quantityKg) }, inventory, finances, reference);
        }

        [Fact]
        public void CalculatesDryMatterFcrAndFeedCostPerKgGainFromActualFeedEvents()
        {
            var id = AnimalId.NewId();
            var identity = new AnimalIdentity(id, "cattle", "bali", "farm",
                AnimalSex.Female, new SimulationTime(0));
            var previous = new AnimalWeightObservation(id, new SimulationTime(24), 10);
            var current = new AnimalWeightObservation(id, new SimulationTime(72), 12);
            var events = new[]
            {
                Record(id, new SimulationTime(36), 2, "feed-fcr-1"),
                Record(id, new SimulationTime(60), 2, "feed-fcr-2")
            };

            var assessment = new AnimalFeedConversionAssessmentEngine().Assess(identity,
                previous, current, events);

            Assert.Equal(48, assessment.ElapsedHours);
            Assert.Equal(2, assessment.WeightGainKg, 6);
            Assert.Equal(4, assessment.TotalFeedAsFedKg, 6);
            Assert.Equal(3.6, assessment.TotalFeedDryMatterKg, 6);
            Assert.Equal(8m, assessment.TotalFeedCost);
            Assert.Equal(2, assessment.FeedingEventCount);
            Assert.Equal(1.8, assessment.DryMatterFeedConversionRatio.Value, 6);
            Assert.Equal(4.0, assessment.FeedCostPerKgWeightGain.Value, 6);
            Assert.Equal(FeedConversionAssessmentStatus.Calculated, assessment.Status);
        }

        [Fact]
        public void DoesNotInventFcrOrCostEfficiencyWhenNoFeedingEventsExist()
        {
            var id = AnimalId.NewId();
            var identity = new AnimalIdentity(id, "goat", "kacang", "farm",
                AnimalSex.Female, new SimulationTime(0));
            var assessment = new AnimalFeedConversionAssessmentEngine().Assess(identity,
                new AnimalWeightObservation(id, new SimulationTime(24), 10),
                new AnimalWeightObservation(id, new SimulationTime(48), 11),
                Array.Empty<FeedConsumptionRecord>());

            Assert.Equal(FeedConversionAssessmentStatus.NoRecordedFeed, assessment.Status);
            Assert.Null(assessment.DryMatterFeedConversionRatio);
            Assert.Null(assessment.FeedCostPerKgWeightGain);
            Assert.Equal(0, assessment.TotalFeedDryMatterKg);
        }

        [Fact]
        public void DoesNotReportEfficiencyWhenWeightGainIsZeroOrNegative()
        {
            var id = AnimalId.NewId();
            var identity = new AnimalIdentity(id, "sheep", "garut", "farm",
                AnimalSex.Unknown, new SimulationTime(0));
            var feed = Record(id, new SimulationTime(36), 2, "feed-fcr-zero-gain");

            var assessment = new AnimalFeedConversionAssessmentEngine().Assess(identity,
                new AnimalWeightObservation(id, new SimulationTime(24), 10),
                new AnimalWeightObservation(id, new SimulationTime(48), 10),
                new[] { feed });

            Assert.Equal(FeedConversionAssessmentStatus.NonPositiveWeightGain, assessment.Status);
            Assert.Null(assessment.DryMatterFeedConversionRatio);
            Assert.Null(assessment.FeedCostPerKgWeightGain);
        }

        [Fact]
        public void RejectsFeedEventsForAnotherAnimalOrOutsideObservationInterval()
        {
            var id = AnimalId.NewId();
            var otherId = AnimalId.NewId();
            var identity = new AnimalIdentity(id, "pig", "local", "farm",
                AnimalSex.Female, new SimulationTime(0));
            var previous = new AnimalWeightObservation(id, new SimulationTime(24), 10);
            var current = new AnimalWeightObservation(id, new SimulationTime(48), 11);

            Assert.Throws<InvalidOperationException>(() =>
                new AnimalFeedConversionAssessmentEngine().Assess(identity, previous, current,
                    new[] { Record(otherId, new SimulationTime(36), 1, "feed-fcr-other") }));
            Assert.Throws<InvalidOperationException>(() =>
                new AnimalFeedConversionAssessmentEngine().Assess(identity, previous, current,
                    new[] { Record(id, new SimulationTime(24), 1, "feed-fcr-boundary") }));
            Assert.Throws<InvalidOperationException>(() =>
                new AnimalFeedConversionAssessmentEngine().Assess(identity, previous, current,
                    new[] { Record(id, new SimulationTime(60), 1, "feed-fcr-late") }));
        }
    }
}