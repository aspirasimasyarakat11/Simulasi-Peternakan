using System;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Stores immutable Astra assessment inputs, queue position and source-observation
    /// provenance. This store never recalculates scores or treatment decisions.
    /// </summary>
    public sealed class SqliteAstraCareAssessmentStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAstraCareAssessmentStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<Guid> AppendAsync(string farmId, Guid queueSnapshotId,
            AstraCareAssessment assessment, int queuePosition, string engineVersion,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (queueSnapshotId == Guid.Empty)
                throw new ArgumentException("Queue snapshot identity is required.", nameof(queueSnapshotId));
            if (assessment == null) throw new ArgumentNullException(nameof(assessment));
            if (queuePosition <= 0)
                throw new ArgumentOutOfRangeException(nameof(queuePosition));
            if (string.IsNullOrWhiteSpace(engineVersion))
                throw new ArgumentException("Engine version is required.", nameof(engineVersion));

            Guid assessmentId = Guid.NewGuid();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (var command = connection.CreateCommand())
            {
                command.Transaction = (SqliteTransaction)transaction;
                command.CommandText = @"INSERT INTO astra_care_assessments
                    (assessment_id, queue_snapshot_id, farm_id, animal_id, species_code, action_code,
                     assessed_hour, welfare_risk, time_urgency, evidence_confidence,
                     assessment_reference, queue_position, engine_version, created_at_utc)
                    VALUES ($id, $queue, $farm, $animal, $species, $action, $hour, $risk, $urgency,
                     $confidence, $reference, $position, $version, $created)";
                command.Parameters.AddWithValue("$id", assessmentId.ToString("D"));
                command.Parameters.AddWithValue("$queue", queueSnapshotId.ToString("D"));
                command.Parameters.AddWithValue("$farm", farmId.Trim());
                command.Parameters.AddWithValue("$animal", assessment.AnimalId.ToString());
                command.Parameters.AddWithValue("$species", assessment.SpeciesCode);
                command.Parameters.AddWithValue("$action", assessment.ActionCode);
                command.Parameters.AddWithValue("$hour", assessment.AssessedAt.TotalHours);
                command.Parameters.AddWithValue("$risk", assessment.WelfareRisk);
                command.Parameters.AddWithValue("$urgency", assessment.TimeUrgency);
                command.Parameters.AddWithValue("$confidence", assessment.EvidenceConfidence);
                command.Parameters.AddWithValue("$reference", assessment.AssessmentReference);
                command.Parameters.AddWithValue("$position", queuePosition);
                command.Parameters.AddWithValue("$version", engineVersion.Trim());
                command.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            foreach (Guid observationId in assessment.SourceObservationIds)
            {
                await using var source = connection.CreateCommand();
                source.Transaction = (SqliteTransaction)transaction;
                source.CommandText = @"INSERT INTO astra_care_assessment_sources
                    (assessment_id, observation_id) VALUES ($assessment, $observation)";
                source.Parameters.AddWithValue("$assessment", assessmentId.ToString("D"));
                source.Parameters.AddWithValue("$observation", observationId.ToString("D"));
                await source.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return assessmentId;
        }
    }
}
