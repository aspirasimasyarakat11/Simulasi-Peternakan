using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Persists traceable, append-only animal production observations and prevents
    /// records from being assigned to a farm that does not currently own the animal.
    /// </summary>
    public sealed class SqliteAnimalProductionStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAnimalProductionStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task AppendAsync(string farmId, AnimalProductionRecord record,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (record == null) throw new ArgumentNullException(nameof(record));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO animal_production_records
                (record_id, farm_id, animal_id, simulation_hour, output_type, quantity,
                 unit_code, quality_score, lot_id, production_stage_code, notes, recorded_at_utc)
                VALUES ($record, $farm, $animal, $hour, $type, $quantity,
                        $unit, $quality, $lot, $stage, $notes, $created)";
            command.Parameters.AddWithValue("$record", record.RecordId.ToString("D"));
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$animal", record.AnimalId.ToString());
            command.Parameters.AddWithValue("$hour", record.RecordedAt.TotalHours);
            command.Parameters.AddWithValue("$type", (int)record.OutputType);
            command.Parameters.AddWithValue("$quantity", record.Quantity);
            command.Parameters.AddWithValue("$unit", record.UnitCode);
            command.Parameters.AddWithValue("$quality", record.QualityScore);
            command.Parameters.AddWithValue("$lot", (object)record.LotId ?? DBNull.Value);
            command.Parameters.AddWithValue("$stage", (object)record.ProductionStageCode ?? DBNull.Value);
            command.Parameters.AddWithValue("$notes", (object)record.Notes ?? DBNull.Value);
            command.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }


        /// <summary>
        /// Summarizes measured production by species, output type, and unit.
        /// This is a physical-output report only; it does not invent sales or revenue.
        /// </summary>
        public async Task<IReadOnlyList<SpeciesProductionSummary>> GetFarmSummaryBySpeciesAsync(
            string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var summaries = new List<SpeciesProductionSummary>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT a.species_code, p.output_type, p.unit_code, SUM(p.quantity),
                CASE WHEN SUM(p.quantity) = 0 THEN 0 ELSE SUM(p.quantity * p.quality_score) / SUM(p.quantity) END,
                COUNT(*), COUNT(DISTINCT p.lot_id), MIN(p.simulation_hour), MAX(p.simulation_hour)
                FROM animal_production_records p
                INNER JOIN animals a ON a.animal_id = p.animal_id
                WHERE p.farm_id = $farm
                GROUP BY a.species_code, p.output_type, p.unit_code
                ORDER BY a.species_code, p.output_type, p.unit_code";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var outputType = (ProductionOutputType)reader.GetInt32(1);
                if (!Enum.IsDefined(typeof(ProductionOutputType), outputType))
                    throw new InvalidOperationException("Database contains an unknown production output type.");
                summaries.Add(new SpeciesProductionSummary(reader.GetString(0), outputType,
                    reader.GetString(2), reader.GetDouble(3), reader.GetDouble(4),
                    reader.GetInt64(5), reader.GetInt64(6), reader.GetInt64(7), reader.GetInt64(8)));
            }
            return summaries.AsReadOnly();
        }

        /// <summary>
        /// Summarizes production without combining incompatible units. Quality is weighted
        /// by produced quantity; lot count excludes unassigned lots.
        /// </summary>
        public async Task<IReadOnlyList<FarmProductionSummary>> GetFarmSummaryAsync(
            string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var summaries = new List<FarmProductionSummary>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT output_type, unit_code, SUM(quantity),
                CASE WHEN SUM(quantity) = 0 THEN 0 ELSE SUM(quantity * quality_score) / SUM(quantity) END,
                COUNT(*), COUNT(DISTINCT lot_id), MIN(simulation_hour), MAX(simulation_hour)
                FROM animal_production_records WHERE farm_id = $farm
                GROUP BY output_type, unit_code ORDER BY output_type, unit_code";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var outputType = (ProductionOutputType)reader.GetInt32(0);
                if (!Enum.IsDefined(typeof(ProductionOutputType), outputType))
                    throw new InvalidOperationException("Database contains an unknown production output type.");
                summaries.Add(new FarmProductionSummary(outputType, reader.GetString(1),
                    reader.GetDouble(2), reader.GetDouble(3), reader.GetInt64(4),
                    reader.GetInt64(5), reader.GetInt64(6), reader.GetInt64(7)));
            }
            return summaries.AsReadOnly();
        }

        public Task<IReadOnlyList<PersistedAnimalProductionRecord>> ReadByAnimalAsync(
            AnimalId animalId, CancellationToken cancellationToken = default) =>
            ReadAsync("animal_id", animalId.ToString(), cancellationToken);

        public Task<IReadOnlyList<PersistedAnimalProductionRecord>> ReadByFarmAsync(
            string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            return ReadAsync("farm_id", farmId.Trim(), cancellationToken);
        }

        /// <summary>Reads one animal's production history recorded by the specified farm.</summary>
        public Task<IReadOnlyList<PersistedAnimalProductionRecord>> ReadByAnimalAndFarmAsync(
            AnimalId animalId, string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            return ReadAsync("animal_id", animalId.ToString(), cancellationToken, farmId.Trim());
        }

        private async Task<IReadOnlyList<PersistedAnimalProductionRecord>> ReadAsync(
            string filterColumn, string filterValue, CancellationToken cancellationToken,
            string farmId = null)
        {
            if (filterColumn != "animal_id" && filterColumn != "farm_id")
                throw new ArgumentOutOfRangeException(nameof(filterColumn));
            if (farmId != null && string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var records = new List<PersistedAnimalProductionRecord>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = $@"SELECT record_id, farm_id, animal_id, simulation_hour,
                output_type, quantity, unit_code, quality_score, lot_id, production_stage_code, notes
                FROM animal_production_records WHERE {filterColumn} = $value
                {(farmId == null ? string.Empty : "AND farm_id = $farm")}
                ORDER BY simulation_hour, record_id";
            command.Parameters.AddWithValue("$value", filterValue);
            if (farmId != null) command.Parameters.AddWithValue("$farm", farmId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var outputType = (ProductionOutputType)reader.GetInt32(4);
                if (!Enum.IsDefined(typeof(ProductionOutputType), outputType))
                    throw new InvalidOperationException("Database contains an unknown production output type.");
                if (!AnimalId.TryParse(reader.GetString(2), out var parsedAnimalId))
                    throw new InvalidOperationException("Database contains an invalid animal ID.");
                records.Add(new PersistedAnimalProductionRecord(
                    Guid.Parse(reader.GetString(0)), reader.GetString(1), parsedAnimalId,
                    new SimulationTime(reader.GetInt64(3)), outputType, reader.GetDouble(5),
                    reader.GetString(6), reader.GetDouble(7),
                    reader.IsDBNull(8) ? null : reader.GetString(8),
                    reader.IsDBNull(9) ? null : reader.GetString(9),
                    reader.IsDBNull(10) ? null : reader.GetString(10)));
            }
            return records.AsReadOnly();
        }
    }
}
