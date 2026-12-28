using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    public sealed class PersistedAnimalProductionClassification
    {
        public Guid ClassificationId { get; }
        public AnimalId AnimalId { get; }
        public string FarmId { get; }
        public string AnimalClass { get; }
        public string ProductionStage { get; }
        public long EffectiveSimulationHour { get; }
        public string SourceReference { get; }
        public string RecordedBy { get; }
        public DateTimeOffset RecordedAtUtc { get; }

        internal PersistedAnimalProductionClassification(Guid classificationId, AnimalId animalId,
            string farmId, string animalClass, string productionStage, long effectiveSimulationHour,
            string sourceReference, string recordedBy, DateTimeOffset recordedAtUtc)
        {
            ClassificationId = classificationId;
            AnimalId = animalId;
            FarmId = farmId;
            AnimalClass = animalClass;
            ProductionStage = productionStage;
            EffectiveSimulationHour = effectiveSimulationHour;
            SourceReference = sourceReference;
            RecordedBy = recordedBy;
            RecordedAtUtc = recordedAtUtc;
        }
    }

    /// <summary>Append-only classification history. Class and stage are explicit observations, never inferred.</summary>
    public sealed class SqliteAnimalProductionClassificationStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAnimalProductionClassificationStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<Guid> AppendAsync(string farmId, AnimalProductionClassification classification,
            DateTimeOffset? recordedAtUtc = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (classification == null) throw new ArgumentNullException(nameof(classification));

            Guid id = Guid.NewGuid();
            DateTimeOffset recorded = (recordedAtUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.Transaction = (SqliteTransaction)transaction;
            command.CommandText = @"INSERT INTO animal_production_classification_history
                (classification_id, animal_id, farm_id, animal_class, production_stage,
                 effective_simulation_hour, source_reference, recorded_by, recorded_at_utc)
                VALUES ($id, $animal, $farm, $class, $stage, $hour, $source, $recorder, $recorded)";
            command.Parameters.AddWithValue("$id", id.ToString("D"));
            command.Parameters.AddWithValue("$animal", classification.AnimalId.ToString());
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$class", classification.AnimalClass);
            command.Parameters.AddWithValue("$stage", classification.ProductionStage);
            command.Parameters.AddWithValue("$hour", classification.EffectiveSimulationHour);
            command.Parameters.AddWithValue("$source", classification.SourceReference);
            command.Parameters.AddWithValue("$recorder", classification.RecordedBy);
            command.Parameters.AddWithValue("$recorded", recorded.ToString("O", CultureInfo.InvariantCulture));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return id;
        }

        public async Task<IReadOnlyList<PersistedAnimalProductionClassification>> ReadByFarmAsync(
            string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var records = new List<PersistedAnimalProductionClassification>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT classification_id, animal_id, farm_id, animal_class,
                production_stage, effective_simulation_hour, source_reference, recorded_by, recorded_at_utc
                FROM animal_production_classification_history
                WHERE farm_id = $farm ORDER BY effective_simulation_hour, classification_id";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                records.Add(ReadRecord(reader));
            return records.AsReadOnly();
        }

        public async Task<PersistedAnimalProductionClassification> GetEffectiveAtAsync(
            AnimalId animalId, long simulationHour, CancellationToken cancellationToken = default)
        {
            if (simulationHour < 0) throw new ArgumentOutOfRangeException(nameof(simulationHour));
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT classification_id, animal_id, farm_id, animal_class,
                production_stage, effective_simulation_hour, source_reference, recorded_by, recorded_at_utc
                FROM animal_production_classification_history
                WHERE animal_id = $animal AND effective_simulation_hour <= $hour
                ORDER BY effective_simulation_hour DESC LIMIT 1";
            command.Parameters.AddWithValue("$animal", animalId.ToString());
            command.Parameters.AddWithValue("$hour", simulationHour);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadRecord(reader) : null;
        }

        private static AnimalId ParseAnimalId(string value)
        {
            if (!AnimalId.TryParse(value, out var animalId))
                throw new InvalidOperationException("Persisted animal ID is invalid.");
            return animalId;
        }

        private static PersistedAnimalProductionClassification ReadRecord(SqliteDataReader reader)
        {
            return new PersistedAnimalProductionClassification(Guid.Parse(reader.GetString(0)),
                ParseAnimalId(reader.GetString(1)), reader.GetString(2), reader.GetString(3),
                reader.GetString(4), reader.GetInt64(5), reader.GetString(6), reader.GetString(7),
                DateTimeOffset.Parse(reader.GetString(8), CultureInfo.InvariantCulture));
        }
    }
}