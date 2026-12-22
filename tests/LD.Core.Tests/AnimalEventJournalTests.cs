using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalEventJournalTests
    {
        [Fact]
        public async Task AppendsMonotonicAggregateSequences()
        {
            var store = new InMemoryEventStore();
            var journal = new AnimalEventJournal(store);

            var first = await journal.AppendNextAsync("Animal", "animal-1", "AnimalRegistered",
                1, new SimulationTime(10), "{\"breed\":\"bali\"}", DateTimeOffset.Parse("2026-12-22T10:00:00+07:00"));
            var second = await journal.AppendNextAsync("Animal", "animal-1", "WeightRecorded",
                1, new SimulationTime(20), "{\"weightKg\":120}", DateTimeOffset.Parse("2026-12-22T11:00:00+07:00"));
            var other = await journal.AppendNextAsync("Animal", "animal-2", "AnimalRegistered",
                1, new SimulationTime(10), "{}", DateTimeOffset.UtcNow);

            Assert.Equal(1, first.AggregateSequence);
            Assert.Equal(2, second.AggregateSequence);
            Assert.Equal(1, other.AggregateSequence);
            Assert.Equal(0, first.RecordedAtUtc.Offset.Ticks);
        }

        [Fact]
        public async Task EventStoreReceivesExpectedPreviousSequence()
        {
            var store = new InMemoryEventStore();
            var journal = new AnimalEventJournal(store);
            await journal.AppendNextAsync("Farm", "farm-1", "FarmCreated", 1,
                default, "{}", DateTimeOffset.UtcNow);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                store.AppendAsync(new DomainEventEnvelope(Guid.NewGuid(), "RaceWon", 1,
                    "Farm", "farm-1", 3, default, DateTimeOffset.UtcNow, "{}"),
                    expectedPreviousSequence: 0));
        }

        [Fact]
        public async Task RejectsMissingEventMetadataBeforeWriting()
        {
            var store = new InMemoryEventStore();
            var journal = new AnimalEventJournal(store);
            await Assert.ThrowsAsync<ArgumentException>(() =>
                journal.AppendNextAsync(" ", "animal-1", "Born", 1, default, "{}", DateTimeOffset.UtcNow));
            Assert.Empty(store.Events);
        }

        private sealed class InMemoryEventStore : IEventStore
        {
            private readonly List<DomainEventEnvelope> _events = new List<DomainEventEnvelope>();
            public IReadOnlyList<DomainEventEnvelope> Events => _events.AsReadOnly();

            public Task AppendAsync(DomainEventEnvelope domainEvent, long expectedPreviousSequence,
                CancellationToken cancellationToken = default)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var latest = _events.Where(x => x.AggregateType == domainEvent.AggregateType &&
                    x.AggregateId == domainEvent.AggregateId)
                    .Select(x => x.AggregateSequence).DefaultIfEmpty(0).Max();
                if (latest != expectedPreviousSequence || domainEvent.AggregateSequence != latest + 1)
                    throw new InvalidOperationException("Aggregate sequence conflict.");
                _events.Add(domainEvent);
                return Task.CompletedTask;
            }

            public Task<IReadOnlyList<DomainEventEnvelope>> ReadAggregateAsync(string aggregateType,
                string aggregateId, long afterSequence = 0, CancellationToken cancellationToken = default)
            {
                IReadOnlyList<DomainEventEnvelope> result = _events.Where(x =>
                    x.AggregateType == aggregateType && x.AggregateId == aggregateId &&
                    x.AggregateSequence > afterSequence).OrderBy(x => x.AggregateSequence).ToArray();
                return Task.FromResult(result);
            }

            public Task<long> GetLatestSequenceAsync(string aggregateType, string aggregateId,
                CancellationToken cancellationToken = default)
            {
                cancellationToken.ThrowIfCancellationRequested();
                long latest = _events.Where(x => x.AggregateType == aggregateType &&
                    x.AggregateId == aggregateId).Select(x => x.AggregateSequence).DefaultIfEmpty(0).Max();
                return Task.FromResult(latest);
            }
        }
    }
}