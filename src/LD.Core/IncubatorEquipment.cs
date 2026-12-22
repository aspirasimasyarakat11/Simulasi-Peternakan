using System;

namespace LivestockDynasty.Core
{
    public enum IncubatorEquipmentStatus
    {
        Offline = 0,
        Running = 1,
        PowerInterrupted = 2,
        MaintenanceRequired = 3
    }

    /// <summary>
    /// Farm-owned incubator equipment. Electrical consumption is rated-load estimation,
    /// not measured energy; actual metering belongs to telemetry integration.
    /// </summary>
    public sealed class IncubatorEquipment
    {
        public string EquipmentId { get; }
        public int EggCapacity { get; }
        public double RatedPowerWatts { get; }
        public long MaintenanceIntervalHours { get; }
        public double ConditionPercent { get; private set; }
        public long OperatingHoursSinceMaintenance { get; private set; }
        public SimulationTime? LastMaintenanceAt { get; private set; }
        public SimulationTime LastStateChangeAt { get; private set; }
        public IncubatorEquipmentStatus Status { get; private set; }
        public double EstimatedEnergyKwh => RatedPowerWatts * OperatingHoursSinceMaintenance / 1000d;
        public bool IsMaintenanceDue => OperatingHoursSinceMaintenance >= MaintenanceIntervalHours || ConditionPercent <= 0;

        public IncubatorEquipment(string equipmentId, int eggCapacity, double ratedPowerWatts,
            long maintenanceIntervalHours, double initialConditionPercent, SimulationTime commissionedAt)
        {
            if (string.IsNullOrWhiteSpace(equipmentId)) throw new ArgumentException("Equipment ID is required.", nameof(equipmentId));
            if (eggCapacity < 1) throw new ArgumentOutOfRangeException(nameof(eggCapacity));
            if (double.IsNaN(ratedPowerWatts) || double.IsInfinity(ratedPowerWatts) || ratedPowerWatts <= 0)
                throw new ArgumentOutOfRangeException(nameof(ratedPowerWatts));
            if (maintenanceIntervalHours < 1) throw new ArgumentOutOfRangeException(nameof(maintenanceIntervalHours));
            if (double.IsNaN(initialConditionPercent) || initialConditionPercent < 0 || initialConditionPercent > 100)
                throw new ArgumentOutOfRangeException(nameof(initialConditionPercent));
            EquipmentId = equipmentId.Trim();
            EggCapacity = eggCapacity;
            RatedPowerWatts = ratedPowerWatts;
            MaintenanceIntervalHours = maintenanceIntervalHours;
            ConditionPercent = initialConditionPercent;
            LastMaintenanceAt = commissionedAt;
            LastStateChangeAt = commissionedAt;
            Status = initialConditionPercent <= 0 ? IncubatorEquipmentStatus.MaintenanceRequired : IncubatorEquipmentStatus.Offline;
        }

        public bool CanAcceptBatch(IncubationBatch batch)
        {
            if (batch == null) throw new ArgumentNullException(nameof(batch));
            return batch.IncubatorId == EquipmentId && batch.Capacity <= EggCapacity &&
                Status == IncubatorEquipmentStatus.Offline && !IsMaintenanceDue;
        }

        public void Start(SimulationTime at)
        {
            EnsureChronological(at);
            if (Status != IncubatorEquipmentStatus.Offline) throw new InvalidOperationException("Equipment must be offline before starting.");
            if (IsMaintenanceDue) throw new InvalidOperationException("Maintenance is due; service the incubator before starting.");
            Status = IncubatorEquipmentStatus.Running;
            LastStateChangeAt = at;
        }

        public void RecordPowerAvailability(SimulationTime at, bool available)
        {
            EnsureChronological(at);
            if (Status != IncubatorEquipmentStatus.Running && Status != IncubatorEquipmentStatus.PowerInterrupted)
                throw new InvalidOperationException("Power status can only be recorded while equipment is active.");
            AccumulateRunningHours(at);
            Status = available ? IncubatorEquipmentStatus.Running : IncubatorEquipmentStatus.PowerInterrupted;
            LastStateChangeAt = at;
        }

        public void Stop(SimulationTime at)
        {
            EnsureChronological(at);
            if (Status != IncubatorEquipmentStatus.Running && Status != IncubatorEquipmentStatus.PowerInterrupted)
                throw new InvalidOperationException("Only active equipment can be stopped.");
            AccumulateRunningHours(at);
            Status = IsMaintenanceDue ? IncubatorEquipmentStatus.MaintenanceRequired : IncubatorEquipmentStatus.Offline;
            LastStateChangeAt = at;
        }

        public void PerformMaintenance(SimulationTime at, double restoredConditionPercent)
        {
            EnsureChronological(at);
            if (Status == IncubatorEquipmentStatus.Running || Status == IncubatorEquipmentStatus.PowerInterrupted)
                throw new InvalidOperationException("Stop equipment before maintenance.");
            if (double.IsNaN(restoredConditionPercent) || restoredConditionPercent <= 0 || restoredConditionPercent > 100)
                throw new ArgumentOutOfRangeException(nameof(restoredConditionPercent));
            ConditionPercent = restoredConditionPercent;
            OperatingHoursSinceMaintenance = 0;
            LastMaintenanceAt = at;
            LastStateChangeAt = at;
            Status = IncubatorEquipmentStatus.Offline;
        }

        private void AccumulateRunningHours(SimulationTime at)
        {
            var elapsed = at.TotalHours - LastStateChangeAt.TotalHours;
            if (Status == IncubatorEquipmentStatus.Running)
                OperatingHoursSinceMaintenance = checked(OperatingHoursSinceMaintenance + elapsed);
            // A running batch is not silently stopped when the service threshold is reached.
            // The threshold blocks the next start after the current run is stopped.
        }

        private void EnsureChronological(SimulationTime at)
        {
            if (at < LastStateChangeAt) throw new ArgumentOutOfRangeException(nameof(at), "Equipment events must be chronological.");
        }
    }
}