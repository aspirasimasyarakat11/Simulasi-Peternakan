using System;
using Xunit;

namespace LivestockDynasty.Core.Tests
{
    public sealed class IncubationExposureSummaryTests
    {
        private static AvianIncubationProfile Chicken() => new AvianIncubationProfile(
            "chicken.general", "chicken", "General chicken line", 21,
            37.5, 38.1, 55, 60, 37.5, 38.1, 65, 70,
            3, 5, 18, 18, "Tips for a Successful Hatch",
            "https://poultry.tamu.edu/wp-content/uploads/sites/14/2023/07/EPS-003-Tips-for-a-Successful-Hatch.pdf",
            "Texas A&M AgriLife Extension");

        [Fact]
        public void SummaryCountsSamplesAndDeviationTypesWithoutInventingExposureDuration()
        {
            var start = new SimulationTime(100);
            var batch = new IncubationBatch(Guid.NewGuid(), "INC-01", Chicken(), start, 2);
            var egg = new AvianEgg(Guid.NewGuid(), AnimalId.NewId(), "chicken", new SimulationTime(90));
            egg.MarkFertilized(AnimalId.NewId());
            batch.AddEgg(egg, new IncubationEggPosition(1, 1, 1));
            batch.Start();

            batch.RecordEnvironment(new IncubationEnvironmentReading(Guid.NewGuid(), "INC-01",
                start.AddHours(1), 37.7, 57, 70, 4));
            batch.RecordEnvironment(new IncubationEnvironmentReading(Guid.NewGuid(), "INC-01",
                start.AddHours(2), 39.0, 57, 0, 4));

            var summary = batch.ExposureSummary;
            Assert.Equal(2, summary.SampleCount);
            Assert.Equal(1, summary.WithinEnvelopeCount);
            Assert.Equal(1, summary.OutsideEnvelopeCount);
            Assert.Equal(start.AddHours(1), summary.FirstReadingAt.Value);
            Assert.Equal(start.AddHours(2), summary.LastReadingAt.Value);
            Assert.Equal(1, summary.DeviationCounts["Temperature outside configured range."]);
            Assert.Equal(1, summary.DeviationCounts["Ventilation reading indicates no air exchange."]);
        }

        [Fact]
        public void BatchRejectsOutOfOrderAndDuplicateTimestampReadings()
        {
            var start = new SimulationTime(100);
            var batch = new IncubationBatch(Guid.NewGuid(), "INC-01", Chicken(), start, 1);
            var egg = new AvianEgg(Guid.NewGuid(), AnimalId.NewId(), "chicken", new SimulationTime(90));
            egg.MarkFertilized(AnimalId.NewId());
            batch.AddEgg(egg, new IncubationEggPosition(1, 1, 1));
            batch.Start();
            batch.RecordEnvironment(new IncubationEnvironmentReading(Guid.NewGuid(), "INC-01",
                start.AddHours(2), 37.7, 57, 70, 4));

            Assert.Throws<InvalidOperationException>(() => batch.RecordEnvironment(
                new IncubationEnvironmentReading(Guid.NewGuid(), "INC-01", start.AddHours(1), 37.7, 57, 70, 4)));
            Assert.Throws<InvalidOperationException>(() => batch.RecordEnvironment(
                new IncubationEnvironmentReading(Guid.NewGuid(), "INC-01", start.AddHours(2), 37.7, 57, 70, 4)));
            Assert.Equal(1, batch.ExposureSummary.SampleCount);
        }
    }
}