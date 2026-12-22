using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>Assigns each active worker to one farm task and optional species/building target.</summary>
    public sealed class SqliteFarmStaffAssignmentStore
    {
        private readonly SqliteDatabase _database;

        public SqliteFarmStaffAssignmentStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<Guid> AssignAsync(Guid staffId, string farmId, string taskCode,
            long assignedHour, Guid? buildingInstanceId = null, string speciesCode = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (string.IsNullOrWhiteSpace(taskCode))
                throw new ArgumentException("Task code is required.", nameof(taskCode));
            if (assignedHour < 0) throw new ArgumentOutOfRangeException(nameof(assignedHour));

            var assignmentId = Guid.NewGuid();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO farm_staff_assignments
                (assignment_id, staff_id, farm_id, building_instance_id, species_code,
                 task_code, assigned_hour, ended_hour, last_updated_hour)
                VALUES ($id, $staff, $farm, $building, $species, $task, $hour, NULL, $hour)";
            command.Parameters.AddWithValue("$id", assignmentId.ToString("D"));
            command.Parameters.AddWithValue("$staff", staffId.ToString("D"));
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$building", buildingInstanceId.HasValue
                ? buildingInstanceId.Value.ToString("D") : (object)DBNull.Value);
            command.Parameters.AddWithValue("$species", string.IsNullOrWhiteSpace(speciesCode)
                ? (object)DBNull.Value : speciesCode.Trim());
            command.Parameters.AddWithValue("$task", taskCode.Trim());
            command.Parameters.AddWithValue("$hour", assignedHour);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            return assignmentId;
        }

        public async Task EndAsync(Guid assignmentId, long endedHour,
            CancellationToken cancellationToken = default)
        {
            if (endedHour < 0) throw new ArgumentOutOfRangeException(nameof(endedHour));
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"UPDATE farm_staff_assignments
                SET ended_hour = $ended, last_updated_hour = $ended
                WHERE assignment_id = $id AND ended_hour IS NULL";
            command.Parameters.AddWithValue("$ended", endedHour);
            command.Parameters.AddWithValue("$id", assignmentId.ToString("D"));
            if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
                throw new InvalidOperationException("Active staff assignment was not found.");
        }

        public async Task<IReadOnlyList<PersistedFarmStaffAssignment>> ReadActiveByFarmAsync(
            string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var assignments = new List<PersistedFarmStaffAssignment>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT a.assignment_id, a.staff_id, a.farm_id,
                s.display_name, s.role_code, s.skill_level, a.building_instance_id,
                a.species_code, a.task_code, a.assigned_hour, a.ended_hour
                FROM farm_staff_assignments a
                INNER JOIN farm_staff_members s ON s.staff_id = a.staff_id
                WHERE a.farm_id = $farm AND a.ended_hour IS NULL
                ORDER BY a.task_code, s.display_name";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                assignments.Add(new PersistedFarmStaffAssignment(Guid.Parse(reader.GetString(0)),
                    Guid.Parse(reader.GetString(1)), reader.GetString(2), reader.GetString(3),
                    reader.GetString(4), reader.GetDouble(5),
                    reader.IsDBNull(6) ? (Guid?)null : Guid.Parse(reader.GetString(6)),
                    reader.IsDBNull(7) ? null : reader.GetString(7), reader.GetString(8),
                    reader.GetInt64(9), reader.IsDBNull(10) ? (long?)null : reader.GetInt64(10)));
            return assignments.AsReadOnly();
        }

        public async Task<IReadOnlyList<PersistedStaffAssignmentEvent>> ReadHistoryAsync(
            Guid assignmentId, CancellationToken cancellationToken = default)
        {
            var events = new List<PersistedStaffAssignmentEvent>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT simulation_hour, event_type, notes
                FROM farm_staff_assignment_history WHERE assignment_id = $id
                ORDER BY simulation_hour";
            command.Parameters.AddWithValue("$id", assignmentId.ToString("D"));
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                events.Add(new PersistedStaffAssignmentEvent(reader.GetInt64(0),
                    reader.GetInt32(1), reader.IsDBNull(2) ? null : reader.GetString(2)));
            return events.AsReadOnly();
        }
    }
}
