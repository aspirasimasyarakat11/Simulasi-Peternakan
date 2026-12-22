using System;

namespace LivestockDynasty.Core
{
    /// <summary>Validated lifecycle state transitions; callers persist the resulting event.</summary>
    public sealed class AnimalLifecycle
    {
        public AnimalLifecycleStatus Status { get; private set; }

        public AnimalLifecycle(AnimalLifecycleStatus initialStatus = AnimalLifecycleStatus.Alive)
        {
            if (!Enum.IsDefined(typeof(AnimalLifecycleStatus), initialStatus))
                throw new ArgumentOutOfRangeException(nameof(initialStatus));
            Status = initialStatus;
        }

        public void MarkDeceased()
        {
            EnsureAlive();
            Status = AnimalLifecycleStatus.Deceased;
        }

        public void MarkSold()
        {
            EnsureAlive();
            Status = AnimalLifecycleStatus.Sold;
        }

        public void MarkTransferred()
        {
            EnsureAlive();
            Status = AnimalLifecycleStatus.Transferred;
        }

        public void MarkMissing()
        {
            EnsureAlive();
            Status = AnimalLifecycleStatus.Missing;
        }

        public void RestoreFromMissing()
        {
            if (Status != AnimalLifecycleStatus.Missing)
                throw new InvalidOperationException("Only a missing animal can be restored.");
            Status = AnimalLifecycleStatus.Alive;
        }

        private void EnsureAlive()
        {
            if (Status != AnimalLifecycleStatus.Alive)
                throw new InvalidOperationException($"Transition is not allowed from status {Status}.");
        }
    }
}
