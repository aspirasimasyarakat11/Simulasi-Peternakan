using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>Persists placed building instances and their chronological state history.</summary>
    public sealed class SqliteFarmBuildingStore
    {
        private readonly SqliteDatabase _database;

        public SqliteFarmBuildingStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<Guid> PlaceAsync(string farmId, Guid blueprintId,
            double positionX, double positionZ, double rotationDegrees,
            double constructionProgress, double structuralCondition, bool isOperational,
            long placedAtHour, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var instanceId = Guid.NewGuid();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO farm_building_instances
                (instance_id, farm_id, blueprint_id, position_x, position_z, rotation_degrees,
                 construction_progress, structural_condition, is_operational, placed_hour, last_updated_hour)
                VALUES ($id, $farm, $blueprint, $x, $z, $rotation, $progress, $condition,
                        $operational, $placed, $updated)";
            command.Parameters.AddWithValue("$id", instanceId.ToString("D"));
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$blueprint", blueprintId.ToString("D"));
            command.Parameters.AddWithValue("$x", positionX);
            command.Parameters.AddWithValue("$z", positionZ);
            command.Parameters.AddWithValue("$rotation", rotationDegrees);
            command.Parameters.AddWithValue("$progress", constructionProgress);
            command.Parameters.AddWithValue("$condition", structuralCondition);
            command.Parameters.AddWithValue("$operational", isOperational ? 1 : 0);
            command.Parameters.AddWithValue("$placed", placedAtHour);
            command.Parameters.AddWithValue("$updated", placedAtHour);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            return instanceId;
        }

        public async Task UpdateStateAsync(Guid instanceId, long updatedAtHour,
            double constructionProgress, double structuralCondition, bool isOperational,
            CancellationToken cancellationToken = default)
        {
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"UPDATE farm_building_instances
                SET construction_progress = $progress, structural_condition = $condition,
                    is_operational = $operational, last_updated_hour = $hour
                WHERE instance_id = $id";
            command.Parameters.AddWithValue("$progress", constructionProgress);
            command.Parameters.AddWithValue("$condition", structuralCondition);
            command.Parameters.AddWithValue("$operational", isOperational ? 1 : 0);
            command.Parameters.AddWithValue("$hour", updatedAtHour);
            command.Parameters.AddWithValue("$id", instanceId.ToString("D"));
            if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
                throw new InvalidOperationException("Building instance was not found.");
        }

        public async Task<IReadOnlyList<PersistedFarmBuildingInstance>> ReadByFarmAsync(
            string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var instances = new List<PersistedFarmBuildingInstance>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT instance_id, blueprint_id, position_x, position_z,
                rotation_degrees, construction_progress, structural_condition, is_operational,
                placed_hour, last_updated_hour FROM farm_building_instances
                WHERE farm_id = $farm ORDER BY placed_hour, instance_id";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                instances.Add(new PersistedFarmBuildingInstance(Guid.Parse(reader.GetString(0)),
                    farmId.Trim(), Guid.Parse(reader.GetString(1)), reader.GetDouble(2), reader.GetDouble(3),
                    reader.GetDouble(4), reader.GetDouble(5), reader.GetDouble(6), reader.GetInt32(7) == 1,
                    new LivestockDynasty.Core.SimulationTime(reader.GetInt64(8)),
                    new LivestockDynasty.Core.SimulationTime(reader.GetInt64(9))));
            return instances.AsReadOnly();
        }

        public async Task<IReadOnlyList<PersistedFarmBuildingStateEvent>> ReadHistoryAsync(
            Guid instanceId, CancellationToken cancellationToken = default)
        {
            var events = new List<PersistedFarmBuildingStateEvent>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT simulation_hour, construction_progress,
                structural_condition, is_operational, notes
                FROM farm_building_state_history WHERE instance_id = $id ORDER BY simulation_hour";
            command.Parameters.AddWithValue("$id", instanceId.ToString("D"));
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                events.Add(new PersistedFarmBuildingStateEvent(
                    new LivestockDynasty.Core.SimulationTime(reader.GetInt64(0)),
                    reader.GetDouble(1), reader.GetDouble(2), reader.GetInt32(3) == 1,
                    reader.IsDBNull(4) ? null : reader.GetString(4)));
            return events.AsReadOnly();
        }
    }
}
