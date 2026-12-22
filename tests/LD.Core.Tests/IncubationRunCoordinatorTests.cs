using System;
using Xunit;

namespace LivestockDynasty.Core.Tests
{
    public sealed class IncubationRunCoordinatorTests
    {
        private static AvianIncubationProfile Chicken() => new AvianIncubationProfile(
            "chicken.general", "chicken", "General chicken line", 21,
            37.5, 38.1, 55, 60, 37.5, 38.1, 65, 70,
            3, 5, 18, 18, "Tips for a Successful Hatch",
            "https://poultry.tamu.edu/wp-content/uploads/sites/14/2023/07/EPS-003-Tips-for-a-Successful-Hatch.pdf",
            "Texas A&M AgriLife Extension");

        private static IncubationBatch ReadyBatch(SimulationTime start)
        {
            var egg = new AvianEgg(Guid.NewGuid(), AnimalId.NewId(), "chicken", start);
            egg.MarkFertilized(AnimalId.NewId());
            var batch = new IncubationBatch(Guid.NewGuid(), "INC-01", Chicken(), start, 24);
            batch.AddEgg(egg, new IncubationEggPosition(1, 1, 1));
            return batch;
        }

        [Fact]
        public void StartBatchStartsEquipmentAndBiologicalBatchTogether()
        {
            var at = new SimulationTime(100);
            var equipment = new IncubatorEquipment("INC-01", 48, 100, 100, 90, at);
            var batch = ReadyBatch(at);
            new IncubationRunCoordinator().StartBatch(equipment, batch, at);
            Assert.Equal(IncubatorEquipmentStatus.Running, equipment.Status);
            Assert.Equal(IncubationBatchStatus.Incubating, batch.Status);
        }

        [Fact]
        public void StartRejectsWrongMachineWithoutMutatingEitherObject()
        {
            var at = new SimulationTime(100);
            var equipment = new IncubatorEquipment("INC-02", 48, 100, 100, 90, at);
            var batch = ReadyBatch(at);
            Assert.Throws<InvalidOperationException>(() =>
                new IncubationRunCoordinator().StartBatch(equipment, batch, at));
            Assert.Equal(IncubatorEquipmentStatus.Offline, equipment.Status);
            Assert.Equal(IncubationBatchStatus.Open, batch.Status);
        }

        [Fact]
        public void PowerLossAndRecoveryAreRecordedWithoutEndingIncubation()
        {
            var at = new SimulationTime(100);
            var equipment = new IncubatorEquipment("INC-01", 48, 100, 100, 90, at);
            var batch = ReadyBatch(at);
            var coordinator = new IncubationRunCoordinator();
            coordinator.StartBatch(equipment, batch, at);
            coordinator.RecordPowerAvailability(equipment, batch, at.AddHours(4), false);
            Assert.Equal(IncubatorEquipmentStatus.PowerInterrupted, equipment.Status);
            Assert.Equal(IncubationBatchStatus.Incubating, batch.Status);
            coordinator.RecordPowerAvailability(equipment, batch, at.AddHours(9), true);
            Assert.Equal(IncubatorEquipmentStatus.Running, equipment.Status);
            Assert.Equal(IncubationBatchStatus.Incubating, batch.Status);
            coordinator.StopEquipment(equipment, batch, at.AddHours(12));
            Assert.Equal(IncubatorEquipmentStatus.Offline, equipment.Status);
            Assert.Equal(IncubationBatchStatus.Incubating, batch.Status);
            Assert.Equal(7L, equipment.OperatingHoursSinceMaintenance);
        }

        [Fact]
        public void StoppedEquipmentCanResumeAnActiveBatch()
        {
            var at = new SimulationTime(100);
            var equipment = new IncubatorEquipment("INC-01", 48, 100, 100, 90, at);
            var batch = ReadyBatch(at);
            var coordinator = new IncubationRunCoordinator();
            coordinator.StartBatch(equipment, batch, at);
            coordinator.StopEquipment(equipment, batch, at.AddHours(2));
            coordinator.ResumeBatch(equipment, batch, at.AddHours(5));
            Assert.Equal(IncubatorEquipmentStatus.Running, equipment.Status);
            Assert.Equal(IncubationBatchStatus.Incubating, batch.Status);
            coordinator.StopEquipment(equipment, batch, at.AddHours(8));
            Assert.Equal(5L, equipment.OperatingHoursSinceMaintenance);
        }
    }
}