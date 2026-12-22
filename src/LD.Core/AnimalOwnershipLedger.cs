using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    public sealed class AnimalOwnershipRecord
    {
        public AnimalId AnimalId { get; }
        public string PreviousOwnerFarmId { get; }
        public string NewOwnerFarmId { get; }
        public SimulationTime TransferredAt { get; }
        public string ReferenceCode { get; }

        internal AnimalOwnershipRecord(AnimalId animalId, string previousOwner,
            string newOwner, SimulationTime transferredAt, string referenceCode)
        {
            AnimalId = animalId;
            PreviousOwnerFarmId = previousOwner;
            NewOwnerFarmId = newOwner;
            TransferredAt = transferredAt;
            ReferenceCode = referenceCode;
        }
    }

    /// <summary>Tracks current ownership separately from immutable animal identity facts.</summary>
    public sealed class AnimalOwnershipLedger
    {
        private readonly Dictionary<AnimalId, string> _owners = new Dictionary<AnimalId, string>();
        private readonly Dictionary<AnimalId, SimulationTime> _lastTransferAt = new Dictionary<AnimalId, SimulationTime>();
        private readonly HashSet<string> _references = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<AnimalOwnershipRecord> _history = new List<AnimalOwnershipRecord>();

        public IReadOnlyList<AnimalOwnershipRecord> History => _history.AsReadOnly();

        public void RegisterInitialOwner(AnimalId animalId, string farmId, SimulationTime registeredAt)
        {
            if (string.IsNullOrWhiteSpace(farmId)) throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (_owners.ContainsKey(animalId)) throw new InvalidOperationException("Initial ownership is already registered.");
            _owners.Add(animalId, farmId.Trim());
            _lastTransferAt.Add(animalId, registeredAt);
        }

        public bool TryGetCurrentOwner(AnimalId animalId, out string farmId) =>
            _owners.TryGetValue(animalId, out farmId);

        public void ValidateTransfer(AnimalId animalId, string sellerFarmId,
            string buyerFarmId, SimulationTime at, string referenceCode)
        {
            if (!_owners.TryGetValue(animalId, out var currentOwner))
                throw new InvalidOperationException("Animal ownership has not been registered.");
            if (string.IsNullOrWhiteSpace(sellerFarmId) || string.IsNullOrWhiteSpace(buyerFarmId))
                throw new ArgumentException("Seller and buyer farm IDs are required.");
            if (!string.Equals(currentOwner, sellerFarmId.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Seller is not the current owner of this animal.");
            if (string.Equals(sellerFarmId.Trim(), buyerFarmId.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Seller and buyer must be different farms.");
            if (at < _lastTransferAt[animalId])
                throw new InvalidOperationException("Ownership transfers must be chronological.");
            if (string.IsNullOrWhiteSpace(referenceCode))
                throw new ArgumentException("Transfer reference code is required.", nameof(referenceCode));
            if (_references.Contains(referenceCode.Trim()))
                throw new InvalidOperationException("Ownership transfer reference already exists.");
        }

        public AnimalOwnershipRecord Transfer(AnimalId animalId, string sellerFarmId,
            string buyerFarmId, SimulationTime at, string referenceCode)
        {
            ValidateTransfer(animalId, sellerFarmId, buyerFarmId, at, referenceCode);
            var record = new AnimalOwnershipRecord(animalId, sellerFarmId.Trim(),
                buyerFarmId.Trim(), at, referenceCode.Trim());
            _owners[animalId] = buyerFarmId.Trim();
            _lastTransferAt[animalId] = at;
            _references.Add(referenceCode.Trim());
            _history.Add(record);
            return record;
        }
    }
}