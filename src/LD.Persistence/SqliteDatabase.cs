using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Creates SQLite connections and coordinates exclusive database replacement.
    /// Every application connection remains registered until it is closed or disposed.
    /// </summary>
    public sealed class SqliteDatabase
    {
        private readonly string _connectionString;
        private readonly object _connectionGate = new object();
        private readonly SemaphoreSlim _exclusiveMutex = new SemaphoreSlim(1, 1);
        private int _activeConnections;
        private bool _exclusiveRequested;
        private TaskCompletionSource<bool> _exclusiveReleased = CompletedSignal();
        private TaskCompletionSource<bool> _connectionsDrained;

        /// <summary>Shared gate for all persistent operations using this database instance.</summary>
        public FarmPersistenceCoordinator Operations { get; }

        public SqliteDatabase(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("SQLite connection string is required.", nameof(connectionString));
            var builder = new SqliteConnectionStringBuilder(connectionString) { ForeignKeys = true };
            _connectionString = builder.ToString();
            Operations = new FarmPersistenceCoordinator();
        }

        public async Task InitializeAsync(string schemaSql, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(schemaSql))
                throw new ArgumentException("Schema SQL is required.", nameof(schemaSql));
            await using var connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = schemaSql;
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        internal async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
        {
            while (true)
            {
                Task waitForExclusiveRelease = null;
                lock (_connectionGate)
                {
                    if (!_exclusiveRequested)
                    {
                        _activeConnections++;
                        break;
                    }
                    waitForExclusiveRelease = _exclusiveReleased.Task;
                }
                await AwaitWithCancellationAsync(waitForExclusiveRelease, cancellationToken).ConfigureAwait(false);
            }

            return await OpenRegisteredConnectionAsync(cancellationToken).ConfigureAwait(false);
        }

        internal async Task<ExclusiveAccessLease> EnterExclusiveAccessAsync(
            CancellationToken cancellationToken = default)
        {
            await _exclusiveMutex.WaitAsync(cancellationToken).ConfigureAwait(false);
            Task waitForConnections = Task.CompletedTask;
            lock (_connectionGate)
            {
                _exclusiveRequested = true;
                _exclusiveReleased = new TaskCompletionSource<bool>(
                    TaskCreationOptions.RunContinuationsAsynchronously);
                if (_activeConnections > 0)
                {
                    _connectionsDrained = new TaskCompletionSource<bool>(
                        TaskCreationOptions.RunContinuationsAsynchronously);
                    waitForConnections = _connectionsDrained.Task;
                }
                else
                {
                    _connectionsDrained = null;
                }
            }

            try
            {
                await AwaitWithCancellationAsync(waitForConnections, cancellationToken).ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                return new ExclusiveAccessLease(this);
            }
            catch
            {
                ReleaseExclusiveAccess();
                throw;
            }
        }

        internal async Task<SqliteConnection> OpenConnectionForExclusiveAccessAsync(
            ExclusiveAccessLease lease, CancellationToken cancellationToken)
        {
            if (lease == null || !lease.IsOwnedBy(this))
                throw new InvalidOperationException("A live exclusive database access lease is required.");
            var connection = new SqliteConnection(_connectionString);
            try
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                return connection;
            }
            catch
            {
                await connection.DisposeAsync().ConfigureAwait(false);
                throw;
            }
        }

        private async Task<SqliteConnection> OpenRegisteredConnectionAsync(CancellationToken cancellationToken)
        {
            var connection = new SqliteConnection(_connectionString);
            int released = 0;
            connection.StateChange += (_, change) =>
            {
                if (change.OriginalState != ConnectionState.Closed &&
                    change.CurrentState == ConnectionState.Closed &&
                    Interlocked.Exchange(ref released, 1) == 0)
                    ReleaseRegisteredConnection();
            };

            try
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                return connection;
            }
            catch
            {
                if (Interlocked.Exchange(ref released, 1) == 0)
                    ReleaseRegisteredConnection();
                await connection.DisposeAsync().ConfigureAwait(false);
                throw;
            }
        }

        private void ReleaseRegisteredConnection()
        {
            lock (_connectionGate)
            {
                if (_activeConnections > 0)
                    _activeConnections--;
                if (_activeConnections == 0 && _exclusiveRequested)
                    _connectionsDrained?.TrySetResult(true);
            }
        }

        private void ReleaseExclusiveAccess()
        {
            lock (_connectionGate)
            {
                _exclusiveRequested = false;
                _connectionsDrained = null;
                _exclusiveReleased.TrySetResult(true);
            }
            _exclusiveMutex.Release();
        }

        private static async Task AwaitWithCancellationAsync(Task task, CancellationToken cancellationToken)
        {
            if (!cancellationToken.CanBeCanceled)
            {
                await task.ConfigureAwait(false);
                return;
            }

            var cancellation = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            using (cancellationToken.Register(() => cancellation.TrySetResult(true)))
            {
                if (await Task.WhenAny(task, cancellation.Task).ConfigureAwait(false) != task)
                    cancellationToken.ThrowIfCancellationRequested();
                await task.ConfigureAwait(false);
            }
        }

        private static TaskCompletionSource<bool> CompletedSignal()
        {
            var signal = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            signal.SetResult(true);
            return signal;
        }

        internal sealed class ExclusiveAccessLease : IDisposable
        {
            private readonly SqliteDatabase _owner;
            private int _disposed;

            internal ExclusiveAccessLease(SqliteDatabase owner) => _owner = owner;

            internal bool IsOwnedBy(SqliteDatabase owner) =>
                ReferenceEquals(_owner, owner) && Volatile.Read(ref _disposed) == 0;

            public void Dispose()
            {
                if (Interlocked.Exchange(ref _disposed, 1) == 0)
                    _owner.ReleaseExclusiveAccess();
            }
        }
    }
}
