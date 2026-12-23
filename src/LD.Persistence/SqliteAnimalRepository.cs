using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>SQLite persistence for immutable animal identity and parentage.</summary>
    public sealed class SqliteAnimalRepository : IAnimalRepository
    {
        private readonly SqliteDatabase _database;

        public SqliteAnimalRepository(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<AnimalIdentity> GetAsync(AnimalId animalId, CancellationToken cancellationToken = default)
        {
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = SelectSql + " WHERE animal_id = $id";
            command.Parameters.AddWithValue("$id", animalId.ToString());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadIdentity(reader) : null;
        }

        public async Task<IReadOnlyList<AnimalIdentity>> GetByFarmAsync(string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId)) throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var animals = new List<AnimalIdentity>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = SelectSql + @" WHERE EXISTS (
                SELECT 1 FROM animal_current_ownership ownership
                WHERE ownership.animal_id = animals.animal_id AND ownership.farm_id = $farm
            ) ORDER BY birth_hour, animal_id";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                animals.Add(ReadIdentity(reader));
            return animals.AsReadOnly();
        }

        public async Task<AnimalLifecycleStatus> GetLifecycleStatusAsync(AnimalId animalId,
            CancellationToken cancellationToken = default)
        {
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT lifecycle_status FROM animals WHERE animal_id=$id";
            command.Parameters.AddWithValue("$id", animalId.ToString());
            var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (value == null || value == DBNull.Value)
                throw new InvalidOperationException("Animal lifecycle status was not found.");
            var status = (AnimalLifecycleStatus)Convert.ToInt32(value);
            if (!Enum.IsDefined(typeof(AnimalLifecycleStatus), status))
                throw new InvalidOperationException("Database contains an unknown animal lifecycle status.");
            return status;
        }

        public async Task AddAsync(AnimalIdentity animal, CancellationToken cancellationToken = default)
        {
            if (animal == null) throw new ArgumentNullException(nameof(animal));
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (var command = connection.CreateCommand())
            {
                command.Transaction = (SqliteTransaction)transaction;
                command.CommandText = @"INSERT INTO animals
                    (animal_id, species_code, breed_id, farm_id, sex, birth_hour, dam_id, sire_id, created_at_utc, birth_time_known)
                    VALUES ($id, $species, $breed, $farm, $sex, $birth, $dam, $sire, $created, $birthKnown)";
                command.Parameters.AddWithValue("$id", animal.Id.ToString());
                command.Parameters.AddWithValue("$species", animal.SpeciesCode);
                command.Parameters.AddWithValue("$breed", animal.BreedId);
                command.Parameters.AddWithValue("$farm", animal.FarmId);
                command.Parameters.AddWithValue("$sex", (int)animal.Sex);
                command.Parameters.AddWithValue("$birth", animal.BirthTime.TotalHours);
                command.Parameters.AddWithValue("$dam", animal.DamId.HasValue ? animal.DamId.Value.ToString() : (object)DBNull.Value);
                command.Parameters.AddWithValue("$sire", animal.SireId.HasValue ? animal.SireId.Value.ToString() : (object)DBNull.Value);
                command.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
                command.Parameters.AddWithValue("$birthKnown", animal.BirthTimeKnown ? 1 : 0);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await using (var ownership = connection.CreateCommand())
            {
                ownership.Transaction = (SqliteTransaction)transaction;
                ownership.CommandText = @"INSERT INTO animal_current_ownership (animal_id, farm_id)
                    VALUES ($animal, $farm)";
                ownership.Parameters.AddWithValue("$animal", animal.Id.ToString());
                ownership.Parameters.AddWithValue("$farm", animal.FarmId);
                await ownership.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<bool> ExistsAsync(AnimalId animalId, CancellationToken cancellationToken = default)
        {
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT EXISTS(SELECT 1 FROM animals WHERE animal_id = $id)";
            command.Parameters.AddWithValue("$id", animalId.ToString());
            var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            return Convert.ToInt64(result) == 1;
        }

        private const string SelectSql = @"SELECT animal_id, species_code, breed_id, farm_id, sex,
            birth_hour, dam_id, sire_id, birth_time_known FROM animals";

        private static AnimalIdentity ReadIdentity(SqliteDataReader reader)
        {
            AnimalId? dam = reader.IsDBNull(6) ? (AnimalId?)null : ParseAnimalId(reader.GetString(6));
            AnimalId? sire = reader.IsDBNull(7) ? (AnimalId?)null : ParseAnimalId(reader.GetString(7));
            return new AnimalIdentity(ParseAnimalId(reader.GetString(0)), reader.GetString(1),
                reader.GetString(2), reader.GetString(3), (AnimalSex)reader.GetInt32(4),
                new SimulationTime(reader.GetInt64(5)), dam, sire, reader.GetInt32(8) == 1);
        }

        private static AnimalId ParseAnimalId(string value)
        {
            if (!AnimalId.TryParse(value, out var id))
                throw new InvalidOperationException("Database contains an invalid animal identifier.");
            return id;
        }
    }
}
