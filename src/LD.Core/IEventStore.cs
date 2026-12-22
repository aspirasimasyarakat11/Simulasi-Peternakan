using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace LivestockDynasty.Core
{
    /// <summary>Append-only event persistence with aggregate sequence concurrency.</summary>
    public interface IEventStore
    {
        Task AppendAsync(DomainEventEnvelope domainEvent, long expectedPreviousSequence,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<DomainEventEnvelope>> ReadAggregateAsync(string aggregateType, string aggregateId,
            long afterSequence = 0, CancellationToken cancellationToken = default);

        Task<long> GetLatestSequenceAsync(string aggregateType, string aggregateId,
            CancellationToken cancellationToken = default);
    }
}
