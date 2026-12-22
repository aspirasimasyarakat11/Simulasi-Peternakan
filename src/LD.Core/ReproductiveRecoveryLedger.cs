using System;
using System.Collections.Generic;

namespace LivestockDynasty.Core
{
    public sealed class ReproductiveRecoveryRecord
    {
        public AnimalId DamId { get; }
        public SimulationTime BirthAt { get; }
        public SimulationTime NextEligibleAt { get; }
        public long RecoveryHours { get; }

        internal ReproductiveRecoveryRecord(AnimalId damId, SimulationTime birthAt, long recoveryHours)
        {
            DamId = damId;
            BirthAt = birthAt;
            RecoveryHours = recoveryHours;
            NextEligibleAt = birthAt.AddHours(recoveryHours);
        }
    }

    /// <summary>Tracks postpartum recovery separately from immutable animal identity.</summary>
    public sealed class ReproductiveRecoveryLedger
    {
        private readonly Dictionary<AnimalId, ReproductiveRecoveryRecord> _records =
            new Dictionary<AnimalId, ReproductiveRecoveryRecord>();

        public void ValidateBirth(AnimalId damId, SimulationTime birthAt, long recoveryHours)
        {
            if (recoveryHours < 0) throw new ArgumentOutOfRangeException(nameof(recoveryHours));
            if (_records.TryGetValue(damId, out var previous))
            {
                if (birthAt < previous.NextEligibleAt)
                    throw new InvalidOperationException("A new birth cannot be recorded before the prior recovery period ends.");
                if (birthAt < previous.BirthAt)
                    throw new InvalidOperationException("Birth records must be chronological.");
            }
        }

        public void RecordBirth(AnimalId damId, SimulationTime birthAt, long recoveryHours)
        {
            ValidateBirth(damId, birthAt, recoveryHours);
            _records[damId] = new ReproductiveRecoveryRecord(damId, birthAt, recoveryHours);
        }

        public bool IsEligible(AnimalId damId, SimulationTime now) =>
            !_records.TryGetValue(damId, out var record) || now >= record.NextEligibleAt;

        public bool TryGetNextEligibleAt(AnimalId damId, out SimulationTime nextEligibleAt)
        {
            if (_records.TryGetValue(damId, out var record))
            {
                nextEligibleAt = record.NextEligibleAt;
                return true;
            }
            nextEligibleAt = default;
            return false;
        }
    }
}