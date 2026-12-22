using System;
using Xunit;

namespace LivestockDynasty.Core.Tests
{
    public sealed class IncubationBatchTests
    {
        private static AvianIncubationProfile Chicken() => new AvianIncubationProfile(
            "chicken.general", "chicken", "General chicken line", 21,
            37.5, 38.1, 55, 60, 37.5, 38.1, 65, 70,
            3, 5, 18, 18, "Tips for a Successful Hatch",
            "https://poultry.tamu.edu/wp-content/uploads/sites/14/2023/07/EPS-003-Tips-for-a-Successful-Hatch.pdf",
            "Texas A&M AgriLife Extension");

        private static AvianEgg FertileEgg(SimulationTime laidAt)
        {
            var egg = new AvianEgg(Guid.NewGuid(), AnimalId.NewId(), "chicken", laidAt);
            egg.MarkFertilized(AnimalId.NewId());
            return egg;
        }

        [Fact]
        public void BatchLoadsEggAndPreservesItsIndividualRecord()
        {
            var start = new SimulationTime(100);
            var egg = FertileEgg(new SimulationTime(90));
            var batch = new IncubationBatch(Guid.NewGuid(), "INC-01", Chicken(), start, 24);
            batch.AddEgg(egg, new IncubationEggPosition(1, 1, 1));
            Assert.Equal(1, batch.EggCount);
            Assert.Equal(23, batch.RemainingCapacity);
            Assert.Equal(AvianEggStatus.Incubating, egg.Status);
            Assert.Equal(start.AddHours(21 * 24), egg.DueAt.Value);
            batch.Start();
            Assert.Equal(IncubationBatchStatus.Incubating, batch.Status);
        }

        [Fact]
        public void BatchRejectsWrongSpeciesAndUnfertilizedEggs()
        {
            var start = new SimulationTime(100);
            var batch = new IncubationBatch(Guid.NewGuid(), "INC-01", Chicken(), start, 2);
            var duck = new AvianEgg(Guid.NewGuid(), AnimalId.NewId(), "duck", new SimulationTime(90));
            duck.MarkFertilized(AnimalId.NewId());
            Assert.Throws<InvalidOperationException>(() => batch.AddEgg(duck, new IncubationEggPosition(1, 1, 1)));
            var infertile = new AvianEgg(Guid.NewGuid(), AnimalId.NewId(), "chicken", new SimulationTime(90));
            Assert.Throws<InvalidOperationException>(() => batch.AddEgg(infertile, new IncubationEggPosition(1, 1, 2)));
        }

        [Fact]
        public void BatchEnforcesCapacityAndUniqueTrayPosition()
        {
            var start = new SimulationTime(100);
            var batch = new IncubationBatch(Guid.NewGuid(), "INC-01", Chicken(), start, 1);
            batch.AddEgg(FertileEgg(new SimulationTime(90)), new IncubationEggPosition(1, 1, 1));
            Assert.Throws<InvalidOperationException>(() => batch.AddEgg(FertileEgg(new SimulationTime(90)), new IncubationEggPosition(1, 1, 2)));
        }

        [Fact]
        public void BatchRecordsSensorReadingAndRejectsAnotherIncubator()
        {
            var start = new SimulationTime(100);
            var batch = new IncubationBatch(Guid.NewGuid(), "INC-01", Chicken(), start, 2);
            batch.AddEgg(FertileEgg(new SimulationTime(90)), new IncubationEggPosition(1, 1, 1));
            batch.Start();
            var reading = new IncubationEnvironmentReading(Guid.NewGuid(), "INC-01", start.AddHours(24 * 5), 37.7, 57, 70, 4);
            Assert.True(batch.RecordEnvironment(reading).IsWithinConfiguredEnvelope);
            Assert.Throws<InvalidOperationException>(() => batch.RecordEnvironment(
                new IncubationEnvironmentReading(Guid.NewGuid(), "INC-02", start.AddHours(24 * 5), 37.7, 57, 70, 4)));
        }

        [Fact]
        public void EmbryoObservationIsLinkedToEggAndCanRecordNonViability()
        {
            var start = new SimulationTime(100);
            var egg = FertileEgg(new SimulationTime(90));
            var batch = new IncubationBatch(Guid.NewGuid(), "INC-01", Chicken(), start, 2);
            batch.AddEgg(egg, new IncubationEggPosition(1, 1, 1));
            batch.Start();
            batch.RecordEmbryoObservation(new EmbryoDevelopmentObservation(Guid.NewGuid(), egg.EggId,
                start.AddHours(24 * 7), 8, "chicken.embryo.day08", false, "No viable development observed.", "keeper-01"));
            Assert.Equal(AvianEggStatus.Failed, egg.Status);
            Assert.Single(batch.EmbryoObservations);
        }

        [Fact]
        public void ObservationCannotBeRecordedForEggOutsideBatch()
        {
            var start = new SimulationTime(100);
            var egg = FertileEgg(new SimulationTime(90));
            var batch = new IncubationBatch(Guid.NewGuid(), "INC-01", Chicken(), start, 2);
            batch.AddEgg(egg, new IncubationEggPosition(1, 1, 1));
            batch.Start();
            var otherEgg = FertileEgg(new SimulationTime(90));
            Assert.Throws<InvalidOperationException>(() => batch.RecordEmbryoObservation(
                new EmbryoDevelopmentObservation(Guid.NewGuid(), otherEgg.EggId, start.AddHours(24), 2,
                    "chicken.embryo.day02", true, null, "keeper-01")));
        }
    }
}