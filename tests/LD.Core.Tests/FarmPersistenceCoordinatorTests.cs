using System;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Persistence;
using Xunit;

namespace LD.Core.Tests
{
    public sealed class FarmPersistenceCoordinatorTests
    {
        [Fact]
        public async Task ExclusiveOperationWaitsForActiveMutationsAndBlocksNewOnes()
        {
            var coordinator = new FarmPersistenceCoordinator();
            var mutation = await coordinator.EnterMutationAsync();
            var exclusiveTask = coordinator.EnterExclusiveAsync();
            Assert.False(exclusiveTask.IsCompleted);

            var waitingMutation = coordinator.EnterMutationAsync();
            Assert.False(waitingMutation.IsCompleted);

            mutation.Dispose();
            var exclusive = await exclusiveTask;
            Assert.True(coordinator.IsExclusiveOperationActive);
            Assert.Equal(0, coordinator.ActiveMutationCount);
            Assert.False(waitingMutation.IsCompleted);

            exclusive.Dispose();
            var nextMutation = await waitingMutation;
            Assert.False(coordinator.IsExclusiveOperationActive);
            Assert.Equal(1, coordinator.ActiveMutationCount);
            nextMutation.Dispose();
        }

        [Fact]
        public async Task QueuedExclusiveOperationsKeepLaterMutationsBlocked()
        {
            var coordinator = new FarmPersistenceCoordinator();
            var initialMutation = await coordinator.EnterMutationAsync();
            Task<IDisposable> firstExclusiveTask = coordinator.EnterExclusiveAsync();
            Task<IDisposable> secondExclusiveTask = coordinator.EnterExclusiveAsync();
            Task<IDisposable> laterMutationTask = coordinator.EnterMutationAsync();

            Assert.False(firstExclusiveTask.IsCompleted);
            Assert.False(secondExclusiveTask.IsCompleted);
            Assert.False(laterMutationTask.IsCompleted);

            initialMutation.Dispose();
            Task<IDisposable> acquiredFirstTask = await Task.WhenAny(firstExclusiveTask, secondExclusiveTask);
            Task<IDisposable> remainingExclusiveTask = acquiredFirstTask == firstExclusiveTask
                ? secondExclusiveTask : firstExclusiveTask;
            using (IDisposable acquiredFirst = await acquiredFirstTask)
            {
                Assert.True(coordinator.IsExclusiveOperationActive);
                Assert.False(laterMutationTask.IsCompleted);
                Assert.False(remainingExclusiveTask.IsCompleted);
            }

            using (IDisposable acquiredSecond = await remainingExclusiveTask)
            {
                Assert.True(coordinator.IsExclusiveOperationActive);
                Assert.False(laterMutationTask.IsCompleted);
            }

            using (IDisposable laterMutation = await laterMutationTask)
            {
                Assert.False(coordinator.IsExclusiveOperationActive);
                Assert.Equal(1, coordinator.ActiveMutationCount);
            }
        }

        [Fact]
        public async Task OnlyTheCurrentExclusiveLeaseIsRecognized()
        {
            var coordinator = new FarmPersistenceCoordinator();
            using (IDisposable mutation = await coordinator.EnterMutationAsync())
                Assert.False(coordinator.IsActiveExclusiveLease(mutation));

            IDisposable expired = await coordinator.EnterExclusiveAsync();
            Assert.True(coordinator.IsActiveExclusiveLease(expired));
            expired.Dispose();
            Assert.False(coordinator.IsActiveExclusiveLease(expired));

            using (IDisposable current = await coordinator.EnterExclusiveAsync())
                Assert.True(coordinator.IsActiveExclusiveLease(current));
        }

        [Fact]
        public async Task MutationsCanRunConcurrently()
        {
            var coordinator = new FarmPersistenceCoordinator();
            var first = await coordinator.EnterMutationAsync();
            var second = await coordinator.EnterMutationAsync();
            Assert.Equal(2, coordinator.ActiveMutationCount);
            first.Dispose();
            second.Dispose();
        }

        [Fact]
        public async Task CancelledExclusiveWaitDoesNotLeaveMutationsBlocked()
        {
            var coordinator = new FarmPersistenceCoordinator();
            var mutation = await coordinator.EnterMutationAsync();
            using var cancellation = new CancellationTokenSource();
            var exclusive = coordinator.EnterExclusiveAsync(cancellation.Token);
            cancellation.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => exclusive);
            var nextMutation = await coordinator.EnterMutationAsync();
            Assert.Equal(2, coordinator.ActiveMutationCount);
            mutation.Dispose();
            nextMutation.Dispose();
        }

        [Fact]
        public async Task CancelledExclusiveWaitRestoresWaitingStateForLaterExclusive()
        {
            var coordinator = new FarmPersistenceCoordinator();
            var mutation = await coordinator.EnterMutationAsync();
            using var cancellation = new CancellationTokenSource();
            var cancelled = coordinator.EnterExclusiveAsync(cancellation.Token);
            cancellation.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);

            mutation.Dispose();
            var exclusive = await coordinator.EnterExclusiveAsync();
            Assert.True(coordinator.IsExclusiveOperationActive);
            exclusive.Dispose();
        }
    }
}
