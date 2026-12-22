using System;
using Xunit;

namespace LivestockDynasty.Core.Tests
{
    public sealed class IncubatorEquipmentTests
    {
        [Fact]
        public void EquipmentTracksRatedEnergyEstimateAndMaintenanceHours()
        {
            var equipment = new IncubatorEquipment("INC-01", 48, 120, 100, 90, new SimulationTime(0));
            equipment.Start(new SimulationTime(0));
            equipment.Stop(new SimulationTime(10));
            Assert.Equal(10L, equipment.OperatingHoursSinceMaintenance);
            Assert.Equal(1.2, equipment.EstimatedEnergyKwh, 8);
            Assert.Equal(IncubatorEquipmentStatus.Offline, equipment.Status);
        }

        [Fact]
        public void PowerInterruptionDoesNotCountAsRunningEnergyHours()
        {
            var equipment = new IncubatorEquipment("INC-01", 48, 100, 100, 90, new SimulationTime(0));
            equipment.Start(new SimulationTime(0));
            equipment.RecordPowerAvailability(new SimulationTime(4), false);
            equipment.RecordPowerAvailability(new SimulationTime(9), true);
            equipment.Stop(new SimulationTime(12));
            Assert.Equal(7L, equipment.OperatingHoursSinceMaintenance);
            Assert.Equal(0.7, equipment.EstimatedEnergyKwh, 8);
        }

        [Fact]
        public void MaintenanceThresholdBlocksRestartUntilServiced()
        {
            var equipment = new IncubatorEquipment("INC-01", 48, 100, 5, 90, new SimulationTime(0));
            equipment.Start(new SimulationTime(0));
            equipment.Stop(new SimulationTime(5));
            Assert.Equal(IncubatorEquipmentStatus.MaintenanceRequired, equipment.Status);
            Assert.Throws<InvalidOperationException>(() => equipment.Start(new SimulationTime(6)));
            equipment.PerformMaintenance(new SimulationTime(6), 95);
            equipment.Start(new SimulationTime(7));
            Assert.Equal(IncubatorEquipmentStatus.Running, equipment.Status);
        }

        [Fact]
        public void BatchMustMatchEquipmentAndCapacity()
        {
            var profile = new AvianIncubationProfile("chicken.general", "chicken", "General chicken line", 21,
                37.5, 38.1, 55, 60, 37.5, 38.1, 65, 70, 3, 5, 18, 18,
                "Tips for a Successful Hatch",
                "https://poultry.tamu.edu/wp-content/uploads/sites/14/2023/07/EPS-003-Tips-for-a-Successful-Hatch.pdf",
                "Texas A&M AgriLife Extension");
            var batch = new IncubationBatch(Guid.NewGuid(), "INC-01", profile, new SimulationTime(0), 24);
            var equipment = new IncubatorEquipment("INC-01", 48, 100, 100, 90, new SimulationTime(0));
            Assert.True(equipment.CanAcceptBatch(batch));
            var tooLarge = new IncubationBatch(Guid.NewGuid(), "INC-01", profile, new SimulationTime(0), 49);
            Assert.False(equipment.CanAcceptBatch(tooLarge));
            var wrongMachine = new IncubationBatch(Guid.NewGuid(), "INC-02", profile, new SimulationTime(0), 12);
            Assert.False(equipment.CanAcceptBatch(wrongMachine));
    }
}
}
