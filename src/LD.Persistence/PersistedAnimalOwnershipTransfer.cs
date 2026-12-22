using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>Immutable ownership transfer event for an individual animal.</summary>
    public sealed class PersistedAnimalOwnershipTransfer
    {
        public Guid TransferId { get; }
        public AnimalId AnimalId { get; }
        public string PreviousOwnerFarmId { get; }
        public string NewOwnerFarmId { get; }
        public SimulationTime TransferredAt { get; }
        public string ReferenceCode { get; }

        public PersistedAnimalOwnershipTransfer(Guid transferId, AnimalId animalId,
            string previousOwnerFarmId, string newOwnerFarmId, SimulationTime transferredAt,
            string referenceCode)
        {
            TransferId = transferId;
            AnimalId = animalId;
            PreviousOwnerFarmId = previousOwnerFarmId;
            NewOwnerFarmId = newOwnerFarmId;
            TransferredAt = transferredAt;
            ReferenceCode = referenceCode;
        }
    }
}
