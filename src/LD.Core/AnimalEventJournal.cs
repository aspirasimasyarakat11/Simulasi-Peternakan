using System;
using System.Threading;
using System.Threading.Tasks;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Coordinates append-only event sequencing. The persistence store must enforce the
    /// expected sequence atomically to protect against concurrent writers.
    /// </summary>
    public sealed class AnimalEventJournal
    {
        private readonly IEventStore _eventStore;

        public AnimalEventJournal(IEventStore eventStore)
        {
            _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
        }

        public async Task<DomainEventEnvelope> AppendNextAsync(
            string aggregateType,
            string aggregateId,
            string eventType,
            int schemaVersion,
            SimulationTime occurredAt,
            string payloadJson,
            DateTimeOffset recordedAtUtc,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(aggregateType)) throw new ArgumentException("Aggregate type is required.", nameof(aggregateType));
            if (string.IsNullOrWhiteSpace(aggregateId)) throw new ArgumentException("Aggregate ID is required.", nameof(aggregateId));

            long previous = await _eventStore.GetLatestSequenceAsync(aggregateType, aggregateId, cancellationToken)
                .ConfigureAwait(false);
            var envelope = new DomainEventEnvelope(Guid.NewGuid(), eventType, schemaVersion,
                aggregateType, aggregateId, checked(previous + 1), occurredAt, recordedAtUtc, payloadJson);

            await _eventStore.AppendAsync(envelope, previous, cancellationToken).ConfigureAwait(false);
            return envelope;
        }
    }
}
