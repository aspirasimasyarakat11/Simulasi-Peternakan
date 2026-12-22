using System;

namespace LivestockDynasty.Core
{
    /// <summary>Metadata wrapper for an append-only domain event.</summary>
    public sealed class DomainEventEnvelope
    {
        public Guid EventId { get; }
        public string EventType { get; }
        public int SchemaVersion { get; }
        public string AggregateType { get; }
        public string AggregateId { get; }
        public long AggregateSequence { get; }
        public SimulationTime OccurredAt { get; }
        public DateTimeOffset RecordedAtUtc { get; }
        public string PayloadJson { get; }

        public DomainEventEnvelope(Guid eventId, string eventType, int schemaVersion,
            string aggregateType, string aggregateId, long aggregateSequence,
            SimulationTime occurredAt, DateTimeOffset recordedAtUtc, string payloadJson)
        {
            if (eventId == Guid.Empty) throw new ArgumentException("Event ID is required.", nameof(eventId));
            if (string.IsNullOrWhiteSpace(eventType)) throw new ArgumentException("Event type is required.", nameof(eventType));
            if (schemaVersion < 1) throw new ArgumentOutOfRangeException(nameof(schemaVersion));
            if (string.IsNullOrWhiteSpace(aggregateType)) throw new ArgumentException("Aggregate type is required.", nameof(aggregateType));
            if (string.IsNullOrWhiteSpace(aggregateId)) throw new ArgumentException("Aggregate ID is required.", nameof(aggregateId));
            if (aggregateSequence < 1) throw new ArgumentOutOfRangeException(nameof(aggregateSequence));
            if (string.IsNullOrWhiteSpace(payloadJson)) throw new ArgumentException("Payload JSON is required.", nameof(payloadJson));
            EventId = eventId; EventType = eventType.Trim(); SchemaVersion = schemaVersion;
            AggregateType = aggregateType.Trim(); AggregateId = aggregateId.Trim();
            AggregateSequence = aggregateSequence; OccurredAt = occurredAt;
            RecordedAtUtc = recordedAtUtc.ToUniversalTime(); PayloadJson = payloadJson;
        }
    }
}
