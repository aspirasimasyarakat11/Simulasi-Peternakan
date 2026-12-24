using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>Append-only official horse career results and derived career summaries.</summary>
    public sealed class SqliteHorseCareerStore
    {
        private readonly SqliteDatabase _database;

        public SqliteHorseCareerStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task AppendResultAsync(string farmId, Guid raceId, AnimalId horseId,
            SimulationTime recordedAt, int placing, double finishTimeSeconds, decimal prizeMoney,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (raceId == Guid.Empty) throw new ArgumentException("Race ID is required.", nameof(raceId));
            if (placing < 1) throw new ArgumentOutOfRangeException(nameof(placing));
            if (double.IsNaN(finishTimeSeconds) || double.IsInfinity(finishTimeSeconds) ||
                finishTimeSeconds <= 0 || finishTimeSeconds >= 1000000)
                throw new ArgumentOutOfRangeException(nameof(finishTimeSeconds));
            if (prizeMoney < 0) throw new ArgumentOutOfRangeException(nameof(prizeMoney));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO horse_race_results
                (race_id, horse_id, farm_id, simulation_hour, placing, finish_time_seconds,
                 prize_money_decimal, recorded_at_utc)
                VALUES ($race, $horse, $farm, $hour, $placing, $finish, $prize, $created)";
            command.Parameters.AddWithValue("$race", raceId.ToString("D"));
            command.Parameters.AddWithValue("$horse", horseId.ToString());
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$hour", recordedAt.TotalHours);
            command.Parameters.AddWithValue("$placing", placing);
            command.Parameters.AddWithValue("$finish", finishTimeSeconds);
            command.Parameters.AddWithValue("$prize", prizeMoney.ToString(CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<PersistedHorseRaceResult>> ReadByHorseAsync(
            AnimalId horseId, CancellationToken cancellationToken = default)
        {
            var results = new List<PersistedHorseRaceResult>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT race_id, farm_id, simulation_hour, placing,
                finish_time_seconds, prize_money_decimal FROM horse_race_results
                WHERE horse_id = $horse ORDER BY simulation_hour, race_id";
            command.Parameters.AddWithValue("$horse", horseId.ToString());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                results.Add(new PersistedHorseRaceResult(Guid.Parse(reader.GetString(0)), horseId,
                    reader.GetString(1), new SimulationTime(reader.GetInt64(2)), reader.GetInt32(3),
                    reader.GetDouble(4), decimal.Parse(reader.GetString(5), CultureInfo.InvariantCulture)));
            return results.AsReadOnly();
        }

        /// <summary>
        /// Reads only race starts recorded while this farm owned the horse.
        /// This is historical farm provenance, not a claim about current ownership.
        /// </summary>
        public async Task<IReadOnlyList<PersistedHorseRaceResult>> ReadByHorseAndFarmAsync(
            AnimalId horseId, string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var results = new List<PersistedHorseRaceResult>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT race_id, farm_id, simulation_hour, placing,
                finish_time_seconds, prize_money_decimal FROM horse_race_results
                WHERE horse_id = $horse AND farm_id = $farm
                ORDER BY simulation_hour, race_id";
            command.Parameters.AddWithValue("$horse", horseId.ToString());
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                results.Add(new PersistedHorseRaceResult(Guid.Parse(reader.GetString(0)), horseId,
                    reader.GetString(1), new SimulationTime(reader.GetInt64(2)), reader.GetInt32(3),
                    reader.GetDouble(4), decimal.Parse(reader.GetString(5), CultureInfo.InvariantCulture)));
            return results.AsReadOnly();
        }

        /// <summary>Builds a career summary from race starts attributed to one farm only.</summary>
        public async Task<PersistedHorseCareerSummary> GetCareerSummaryByHorseAndFarmAsync(
            AnimalId horseId, string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT COUNT(*),
                SUM(CASE WHEN placing = 1 THEN 1 ELSE 0 END),
                SUM(CASE WHEN placing <= 3 THEN 1 ELSE 0 END),
                COALESCE(SUM(CAST(prize_money_decimal AS NUMERIC)), 0),
                MIN(finish_time_seconds)
                FROM horse_race_results WHERE horse_id = $horse AND farm_id = $farm";
            command.Parameters.AddWithValue("$horse", horseId.ToString());
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
            int starts = reader.GetInt32(0);
            if (starts == 0) return null;
            decimal prize = decimal.Parse(Convert.ToString(reader.GetValue(3), CultureInfo.InvariantCulture),
                CultureInfo.InvariantCulture);
            return new PersistedHorseCareerSummary(horseId, starts, reader.GetInt32(1),
                reader.GetInt32(2), prize, reader.GetDouble(4));
        }

        public async Task<PersistedHorseCareerSummary> GetCareerSummaryAsync(AnimalId horseId,
            CancellationToken cancellationToken = default)
        {
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT COUNT(*),
                SUM(CASE WHEN placing = 1 THEN 1 ELSE 0 END),
                SUM(CASE WHEN placing <= 3 THEN 1 ELSE 0 END),
                COALESCE(SUM(CAST(prize_money_decimal AS NUMERIC)), 0),
                MIN(finish_time_seconds)
                FROM horse_race_results WHERE horse_id = $horse";
            command.Parameters.AddWithValue("$horse", horseId.ToString());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
            int starts = reader.GetInt32(0);
            if (starts == 0) return null;
            decimal prize = decimal.Parse(Convert.ToString(reader.GetValue(3), CultureInfo.InvariantCulture),
                CultureInfo.InvariantCulture);
            return new PersistedHorseCareerSummary(horseId, starts, reader.GetInt32(1),
                reader.GetInt32(2), prize, reader.GetDouble(4));
        }
    }
}
