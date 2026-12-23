using System;
using System.Threading;
using System.Threading.Tasks;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Coordinates farm mutations with exclusive snapshot/restore operations.
    /// Mutations may run concurrently; exclusive operations drain active mutations
    /// and prevent new mutations from entering until the exclusive lease is released.
    /// </summary>
    public sealed class FarmPersistenceCoordinator
    {
        private readonly object _sync = new object();
        private TaskCompletionSource<bool> _changed = CreateSignal();
        private int _activeMutations;
        private int _waitingExclusive;
        private bool _exclusive;

        public int ActiveMutationCount
        {
            get { lock (_sync) return _activeMutations; }
        }

        public bool IsExclusiveOperationActive
        {
            get { lock (_sync) return _exclusive; }
        }

        public async Task<IDisposable> EnterMutationAsync(CancellationToken cancellationToken = default)
        {
            while (true)
            {
                Task waitTask;
                lock (_sync)
                {
                    if (!_exclusive && _waitingExclusive == 0)
                    {
                        _activeMutations++;
                        return new Lease(this, false);
                    }
                    waitTask = _changed.Task;
                }
                await waitTask.WaitAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        public async Task<IDisposable> EnterExclusiveAsync(CancellationToken cancellationToken = default)
        {
            lock (_sync) _waitingExclusive++;
            try
            {
                while (true)
                {
                    Task waitTask;
                    lock (_sync)
                    {
                        if (!_exclusive && _activeMutations == 0)
                        {
                            _waitingExclusive--;
                            _exclusive = true;
                            return new Lease(this, true);
                        }
                        waitTask = _changed.Task;
                    }
                    await waitTask.WaitAsync(cancellationToken).ConfigureAwait(false);
                }
            }
            catch
            {
                lock (_sync)
                {
                    _waitingExclusive--;
                    PulseLocked();
                }
                throw;
            }
        }

        private void Exit(bool exclusive)
        {
            lock (_sync)
            {
                if (exclusive)
                {
                    if (!_exclusive) throw new InvalidOperationException("No exclusive farm operation is active.");
                    _exclusive = false;
                }
                else
                {
                    if (_activeMutations <= 0) throw new InvalidOperationException("No farm mutation lease is active.");
                    _activeMutations--;
                }
                PulseLocked();
            }
        }

        private void PulseLocked()
        {
            var previous = _changed;
            _changed = CreateSignal();
            previous.TrySetResult(true);
        }

        private static TaskCompletionSource<bool> CreateSignal() =>
            new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        private sealed class Lease : IDisposable
        {
            private FarmPersistenceCoordinator _owner;
            private readonly bool _exclusive;

            public Lease(FarmPersistenceCoordinator owner, bool exclusive)
            {
                _owner = owner;
                _exclusive = exclusive;
            }

            public void Dispose()
            {
                Interlocked.Exchange(ref _owner, null)?.Exit(_exclusive);
            }
        }
    }
}
