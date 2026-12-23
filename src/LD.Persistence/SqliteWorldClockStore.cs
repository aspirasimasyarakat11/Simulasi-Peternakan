using System;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>Persists the singleton simulation clock, including fractional-hour progress.</summary>
    public sealed class SqliteWorldClockStore : IWorldClockStore
    {
        private readonly SqliteDatabase _database;

        public SqliteWorldClockStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<WorldClockSnapshot> LoadAsync(CancellationToken cancellationToken = default)
        {
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT total_simulation_hours, real_time_accumulator_seconds,
                speed_multiplier, saved_at_utc FROM world_clock_state WHERE singleton_id = 1";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) return null;
            return new WorldClockSnapshot(new SimulationTime(reader.GetInt64(0)), reader.GetDouble(1),
                reader.GetDouble(2), DateTimeOffset.Parse(reader.GetString(3)));
        }

        public async Task SaveAsync(WorldClockSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            using var mutationLease = await _database.Operations
                .EnterMutationAsync(cancellationToken).ConfigureAwait(false);
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO world_clock_state
                (singleton_id, total_simulation_hours, real_time_accumulator_seconds,
                 clock_model_version, speed_multiplier, saved_at_utc)
                VALUES (1, $hours, $accumulator, 1, $speed, $saved)
                ON CONFLICT(singleton_id) DO UPDATE SET
                total_simulation_hours = excluded.total_simulation_hours,
                real_time_accumulator_seconds = excluded.real_time_accumulator_seconds,
                speed_multiplier = excluded.speed_multiplier,
                saved_at_utc = excluded.saved_at_utc";
            command.Parameters.AddWithValue("$hours", snapshot.CurrentTime.TotalHours);
            command.Parameters.AddWithValue("$accumulator", snapshot.AccumulatorSeconds);
            command.Parameters.AddWithValue("$speed", snapshot.SpeedMultiplier);
            command.Parameters.AddWithValue("$saved", snapshot.SavedAtUtc.ToString("O"));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
