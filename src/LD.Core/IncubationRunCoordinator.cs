using System;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Coordinates the physical incubator and its biological batch lifecycle.
    /// The batch remains biologically active during a power interruption or a controlled
    /// equipment stop; environmental exposure must continue to be recorded by the batch.
    /// </summary>
    public sealed class IncubationRunCoordinator
    {
        public void StartBatch(IncubatorEquipment equipment, IncubationBatch batch, SimulationTime at)
        {
            ValidatePair(equipment, batch);
            if (batch.Status != IncubationBatchStatus.Open)
                throw new InvalidOperationException("Only an open batch can begin a new run.");
            if (batch.EggCount == 0)
                throw new InvalidOperationException("Cannot start an empty incubation batch.");
            if (at != batch.StartedAt)
                throw new InvalidOperationException("Equipment and batch must start at the batch's configured start time.");
            if (!equipment.CanAcceptBatch(batch))
                throw new InvalidOperationException("Incubator is unavailable, incompatible, over capacity, or requires maintenance.");

            // All batch preconditions are checked before mutating either object.
            equipment.Start(at);
            batch.Start();
        }

        public void ResumeBatch(IncubatorEquipment equipment, IncubationBatch batch, SimulationTime at)
        {
            ValidatePair(equipment, batch);
            if (batch.Status != IncubationBatchStatus.Incubating)
                throw new InvalidOperationException("Only an incubating batch can resume.");
            if (equipment.Status != IncubatorEquipmentStatus.Offline)
                throw new InvalidOperationException("Equipment must be offline before it can resume.");
            if (batch.IncubatorId != equipment.EquipmentId || batch.Capacity > equipment.EggCapacity)
                throw new InvalidOperationException("Batch is not compatible with this incubator.");
            equipment.Start(at);
        }

        public void RecordPowerAvailability(IncubatorEquipment equipment, IncubationBatch batch,
            SimulationTime at, bool available)
        {
            ValidatePair(equipment, batch);
            if (batch.Status != IncubationBatchStatus.Incubating)
                throw new InvalidOperationException("Power events require an active incubation batch.");
            equipment.RecordPowerAvailability(at, available);
        }

        public void StopEquipment(IncubatorEquipment equipment, IncubationBatch batch, SimulationTime at)
        {
            ValidatePair(equipment, batch);
            if (batch.Status != IncubationBatchStatus.Incubating)
                throw new InvalidOperationException("Only an active incubation batch can stop its equipment.");
            equipment.Stop(at);
        }

        private static void ValidatePair(IncubatorEquipment equipment, IncubationBatch batch)
        {
            if (equipment == null) throw new ArgumentNullException(nameof(equipment));
            if (batch == null) throw new ArgumentNullException(nameof(batch));
            if (!string.Equals(equipment.EquipmentId, batch.IncubatorId, StringComparison.Ordinal))
                throw new InvalidOperationException("Batch and equipment IDs do not match.");
        }
    }
}