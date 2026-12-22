using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>Append-only SQLite event store with optimistic aggregate-sequence checks.</summary>
    public sealed class SqliteEventStore : IEventStore
    {
        private readonly SqliteDatabase _database;

        public SqliteEventStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task AppendAsync(DomainEventEnvelope domainEvent, long expectedPreviousSequence,
            CancellationToken cancellationToken = default)
        {
            if (domainEvent == null) throw new ArgumentNullException(nameof(domainEvent));
            if (expectedPreviousSequence < 0) throw new ArgumentOutOfRangeException(nameof(expectedPreviousSequence));
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            await using (var check = connection.CreateCommand())
            {
                check.Transaction = (SqliteTransaction)transaction;
                check.CommandText = @"SELECT COALESCE(MAX(aggregate_sequence), 0) FROM animal_events
                    WHERE aggregate_type = $type AND aggregate_id = $id";
                check.Parameters.AddWithValue("$type", domainEvent.AggregateType);
                check.Parameters.AddWithValue("$id", domainEvent.AggregateId);
                var latest = Convert.ToInt64(await check.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
                if (latest != expectedPreviousSequence || domainEvent.AggregateSequence != latest + 1)
                    throw new InvalidOperationException("Aggregate sequence conflict.");
            }

            await using (var insert = connection.CreateCommand())
            {
                insert.Transaction = (SqliteTransaction)transaction;
                insert.CommandText = @"INSERT INTO animal_events
                    (event_id, aggregate_type, aggregate_id, aggregate_sequence, event_type,
                     schema_version, simulation_hour, recorded_at_utc, payload_json)
                    VALUES ($event, $type, $aggregate, $sequence, $kind, $version, $hour, $recorded, $payload)";
                insert.Parameters.AddWithValue("$event", domainEvent.EventId.ToString("D"));
                insert.Parameters.AddWithValue("$type", domainEvent.AggregateType);
                insert.Parameters.AddWithValue("$aggregate", domainEvent.AggregateId);
                insert.Parameters.AddWithValue("$sequence", domainEvent.AggregateSequence);
                insert.Parameters.AddWithValue("$kind", domainEvent.EventType);
                insert.Parameters.AddWithValue("$version", domainEvent.SchemaVersion);
                insert.Parameters.AddWithValue("$hour", domainEvent.OccurredAt.TotalHours);
                insert.Parameters.AddWithValue("$recorded", domainEvent.RecordedAtUtc.ToString("O"));
                insert.Parameters.AddWithValue("$payload", domainEvent.PayloadJson);
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<DomainEventEnvelope>> ReadAggregateAsync(string aggregateType,
            string aggregateId, long afterSequence = 0, CancellationToken cancellationToken = default)
        {
            var events = new List<DomainEventEnvelope>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT event_id, event_type, schema_version, aggregate_type, aggregate_id,
                aggregate_sequence, simulation_hour, recorded_at_utc, payload_json
                FROM animal_events WHERE aggregate_type = $type AND aggregate_id = $id
                AND aggregate_sequence > $after ORDER BY aggregate_sequence";
            command.Parameters.AddWithValue("$type", aggregateType);
            command.Parameters.AddWithValue("$id", aggregateId);
            command.Parameters.AddWithValue("$after", afterSequence);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                events.Add(new DomainEventEnvelope(Guid.Parse(reader.GetString(0)), reader.GetString(1),
                    reader.GetInt32(2), reader.GetString(3), reader.GetString(4), reader.GetInt64(5),
                    new SimulationTime(reader.GetInt64(6)), DateTimeOffset.Parse(reader.GetString(7)),
                    reader.GetString(8)));
            return events.AsReadOnly();
        }

        public async Task<long> GetLatestSequenceAsync(string aggregateType, string aggregateId,
            CancellationToken cancellationToken = default)
        {
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT COALESCE(MAX(aggregate_sequence), 0) FROM animal_events
                WHERE aggregate_type = $type AND aggregate_id = $id";
            command.Parameters.AddWithValue("$type", aggregateType);
            command.Parameters.AddWithValue("$id", aggregateId);
            return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
        }
    }
}
