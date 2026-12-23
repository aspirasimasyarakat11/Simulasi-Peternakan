using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>Immutable, farm-scoped mating exposure history for laying hens and ducks.</summary>
    public sealed class SqliteAvianMatingStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAvianMatingStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task AppendAsync(string farmId, AvianMatingRecord mating,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (mating == null) throw new ArgumentNullException(nameof(mating));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO avian_mating_records
                (mating_id, farm_id, dam_id, sire_id, species_code, mated_hour, recorded_at_utc)
                VALUES ($id, $farm, $dam, $sire, $species, $hour, $recorded)";
            command.Parameters.AddWithValue("$id", mating.MatingId.ToString("D"));
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$dam", mating.DamId.ToString());
            command.Parameters.AddWithValue("$sire", mating.SireId.ToString());
            command.Parameters.AddWithValue("$species", mating.SpeciesCode);
            command.Parameters.AddWithValue("$hour", mating.MatedAt.TotalHours);
            command.Parameters.AddWithValue("$recorded", DateTimeOffset.UtcNow.ToString("O"));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<AvianMatingRecord>> ReadByDamAsync(string farmId,
            AnimalId damId, CancellationToken cancellationToken = default)
        {
            ValidateFarmId(farmId);
            return ReadAsync("dam_id", farmId.Trim(), damId.ToString(), cancellationToken);
        }

        public Task<IReadOnlyList<AvianMatingRecord>> ReadBySireAsync(string farmId,
            AnimalId sireId, CancellationToken cancellationToken = default)
        {
            ValidateFarmId(farmId);
            return ReadAsync("sire_id", farmId.Trim(), sireId.ToString(), cancellationToken);
        }

        public Task<IReadOnlyList<AvianMatingRecord>> ReadByFarmAsync(string farmId,
            CancellationToken cancellationToken = default)
        {
            ValidateFarmId(farmId);
            return ReadAsync(null, farmId.Trim(), null, cancellationToken);
        }

        private async Task<IReadOnlyList<AvianMatingRecord>> ReadAsync(string filterColumn,
            string farmId, string animalId, CancellationToken cancellationToken)
        {
            if (filterColumn != null && filterColumn != "dam_id" && filterColumn != "sire_id")
                throw new ArgumentOutOfRangeException(nameof(filterColumn));
            var records = new List<AvianMatingRecord>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT mating_id, dam_id, sire_id, species_code, mated_hour
                FROM avian_mating_records WHERE farm_id=$farm" +
                (filterColumn == null ? "" : " AND " + filterColumn + "=$animal") +
                " ORDER BY mated_hour, mating_id";
            command.Parameters.AddWithValue("$farm", farmId);
            if (filterColumn != null) command.Parameters.AddWithValue("$animal", animalId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                if (!AnimalId.TryParse(reader.GetString(1), out var damId) ||
                    !AnimalId.TryParse(reader.GetString(2), out var sireId))
                    throw new InvalidOperationException("Database contains an invalid avian mating parent ID.");
                records.Add(AvianMatingRecord.Restore(Guid.Parse(reader.GetString(0)),
                    damId, sireId, reader.GetString(3), new SimulationTime(reader.GetInt64(4))));
            }
            return records.AsReadOnly();
        }

        private static void ValidateFarmId(string farmId)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
        }
    }
}
