using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class FeedingGrowthReportValidationTests
    {
        [Fact]
        public void RejectsNegativeOfferedQuantityAndDuplicateEventIds()
        {
            // The integration suite exercises valid persisted histories. These focused
            // guards ensure corrupted or duplicated summaries cannot inflate a report.
            var animalId = AnimalId.NewId();
            var animal = new AnimalIdentity(animalId, "cattle", "bali", "farm",
                AnimalSex.Male, new SimulationTime(0), null, null);
            var previous = new AnimalConditionSnapshot(animalId, new SimulationTime(100), 100, 3, 90, 90, 5);
            var current = new AnimalConditionSnapshot(animalId, new SimulationTime(124), 102, 3, 90, 90, 5);
            var invalid = new AnimalFeedConsumptionSummary("bad", "farm", animalId.ToString(),
                110, -1, 1m, "IDR", "bad-reference", DateTimeOffset.UtcNow);
            Assert.Throws<InvalidOperationException>(() => new AnimalFeedingGrowthReportEngine()
                .Build(animal, previous, current, new[] { invalid },
                    Array.Empty<AnimalFeedDisappearanceSummary>()));

            var duplicate = new AnimalFeedConsumptionSummary("same", "farm", animalId.ToString(),
                110, 1, 1m, "IDR", "duplicate-reference", DateTimeOffset.UtcNow);
            Assert.Throws<InvalidOperationException>(() => new AnimalFeedingGrowthReportEngine()
                .Build(animal, previous, current, new[] { duplicate, duplicate },
                    Array.Empty<AnimalFeedDisappearanceSummary>()));
        }

        [Fact]
        public void RejectsFeedEventsFromDifferentFarmsInOneGrowthReport()
        {
            var animalId = AnimalId.NewId();
            var animal = new AnimalIdentity(animalId, "pig", "landrace", "farm-a",
                AnimalSex.Female, new SimulationTime(0));
            var previous = new AnimalConditionSnapshot(animalId, new SimulationTime(100), 20, 3, 90, 90, 5);
            var current = new AnimalConditionSnapshot(animalId, new SimulationTime(124), 22, 3, 90, 90, 5);
            var feeding = new AnimalFeedConsumptionSummary("feed-a", "farm-a", animalId.ToString(),
                110, 1, 1000m, "IDR", "feed-ref", DateTimeOffset.UtcNow);
            var disappearance = new AnimalFeedDisappearanceSummary("loss-b", "farm-b", animalId.ToString(),
                111, 1, 0, 0, 1, 0, 0, 0, true, "loss-ref", DateTimeOffset.UtcNow);

            Assert.Throws<InvalidOperationException>(() => new AnimalFeedingGrowthReportEngine()
                .Build(animal, previous, current, new[] { feeding }, new[] { disappearance }));
        }

        [Fact]
        public void RejectsNegativeSimulationHoursInFeedHistory()
        {
            var animalId = AnimalId.NewId();
            var animal = new AnimalIdentity(animalId, "pig", "landrace", "farm-a",
                AnimalSex.Female, new SimulationTime(0));
            var previous = new AnimalConditionSnapshot(animalId, new SimulationTime(100), 20, 3, 90, 90, 5);
            var current = new AnimalConditionSnapshot(animalId, new SimulationTime(124), 22, 3, 90, 90, 5);
            var feeding = new AnimalFeedConsumptionSummary("feed-a", "farm-a", animalId.ToString(),
                -1, 1, 1000m, "IDR", "feed-ref", DateTimeOffset.UtcNow);

            Assert.Throws<InvalidOperationException>(() => new AnimalFeedingGrowthReportEngine()
                .Build(animal, previous, current, new[] { feeding },
                    Array.Empty<AnimalFeedDisappearanceSummary>()));
        }

    }
}
