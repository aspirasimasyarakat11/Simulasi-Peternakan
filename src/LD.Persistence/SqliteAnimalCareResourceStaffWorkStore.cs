using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Species;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>Immutable record of completed herd-level resource-care staff work.</summary>
    public sealed class PersistedAnimalCareResourceStaffWork
    {
        public Guid WorkEventId { get; }
        public Guid AssignmentId { get; }
        public string FarmId { get; }
        public string SpeciesCode { get; }
        public string ReasonCode { get; }
        public long SimulationHour { get; }
        public int AffectedAnimalCount { get; }
        public double CompletedWorkUnits { get; }
        public double HoursUsed { get; }
        public string Notes { get; }
        public DateTimeOffset RecordedAtUtc { get; }

        internal PersistedAnimalCareResourceStaffWork(Guid workEventId, Guid assignmentId,
            string farmId, string speciesCode, string reasonCode, long simulationHour,
            int affectedAnimalCount, double completedWorkUnits, double hoursUsed,
            string notes, DateTimeOffset recordedAtUtc)
        {
            WorkEventId = workEventId;
            AssignmentId = assignmentId;
            FarmId = farmId;
            SpeciesCode = speciesCode;
            ReasonCode = reasonCode;
            SimulationHour = simulationHour;
            AffectedAnimalCount = affectedAnimalCount;
            CompletedWorkUnits = completedWorkUnits;
            HoursUsed = hoursUsed;
            Notes = notes;
            RecordedAtUtc = recordedAtUtc;
        }
    }

    /// <summary>
    /// Append-only persistence for completed water/environment review work.
    /// Work units and elapsed hours are supplied by the operational caller, not inferred
    /// from biological profiles or resource shortfall measurements.
    /// </summary>
    public sealed class SqliteAnimalCareResourceStaffWorkStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAnimalCareResourceStaffWorkStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<Guid> AppendAsync(string farmId, AnimalCareResourceTask task,
            Guid assignmentId, long simulationHour, double completedWorkUnits,
            double hoursUsed, string notes = null,
            DateTimeOffset? recordedAtUtc = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (task == null) throw new ArgumentNullException(nameof(task));
            if (assignmentId == Guid.Empty)
                throw new ArgumentException("Staff assignment ID cannot be empty.", nameof(assignmentId));
            if (task.AffectedAnimalCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(task), "Affected animal count must be positive.");
            if (double.IsNaN(completedWorkUnits) || double.IsInfinity(completedWorkUnits) || completedWorkUnits <= 0)
                throw new ArgumentOutOfRangeException(nameof(completedWorkUnits));
            if (double.IsNaN(hoursUsed) || double.IsInfinity(hoursUsed) || hoursUsed <= 0)
                throw new ArgumentOutOfRangeException(nameof(hoursUsed));
            if (simulationHour < 0)
                throw new ArgumentOutOfRangeException(nameof(simulationHour));

            string reason = task.ReasonCode;
            if (reason != "clean_water_shortfall" &&
                reason != "temperature_outside_reference" &&
                reason != "humidity_outside_reference")
                throw new ArgumentException("Unsupported resource-care reason code.", nameof(task));

            Guid eventId = Guid.NewGuid();
            DateTimeOffset recorded = (recordedAtUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.Transaction = (SqliteTransaction)transaction;
            command.CommandText = @"INSERT INTO animal_care_resource_staff_work
                (work_event_id, assignment_id, farm_id, species_code, reason_code,
                 simulation_hour, affected_animal_count, completed_work_units,
                 hours_used, notes, recorded_at_utc)
                VALUES ($event, $assignment, $farm, $species, $reason, $hour,
                        $count, $units, $hours, $notes, $recorded)";
            command.Parameters.AddWithValue("$event", eventId.ToString("D"));
            command.Parameters.AddWithValue("$assignment", assignmentId.ToString("D"));
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$species", task.SpeciesCode);
            command.Parameters.AddWithValue("$reason", reason);
            command.Parameters.AddWithValue("$hour", simulationHour);
            command.Parameters.AddWithValue("$count", task.AffectedAnimalCount);
            command.Parameters.AddWithValue("$units", completedWorkUnits);
            command.Parameters.AddWithValue("$hours", hoursUsed);
            command.Parameters.AddWithValue("$notes", (object)notes ?? DBNull.Value);
            command.Parameters.AddWithValue("$recorded", recorded.ToString("O", CultureInfo.InvariantCulture));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return eventId;
        }

        public async Task<IReadOnlyList<PersistedAnimalCareResourceStaffWork>> GetByFarmAsync(
            string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var result = new List<PersistedAnimalCareResourceStaffWork>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT work_event_id, assignment_id, farm_id, species_code,
                reason_code, simulation_hour, affected_animal_count, completed_work_units,
                hours_used, notes, recorded_at_utc
                FROM animal_care_resource_staff_work
                WHERE farm_id = $farm ORDER BY simulation_hour, work_event_id";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                result.Add(new PersistedAnimalCareResourceStaffWork(
                    Guid.Parse(reader.GetString(0)), Guid.Parse(reader.GetString(1)),
                    reader.GetString(2), reader.GetString(3), reader.GetString(4),
                    reader.GetInt64(5), reader.GetInt32(6), reader.GetDouble(7),
                    reader.GetDouble(8), reader.IsDBNull(9) ? null : reader.GetString(9),
                    DateTimeOffset.Parse(reader.GetString(10), CultureInfo.InvariantCulture)));
            }
            return result.AsReadOnly();
        }
    }
}
