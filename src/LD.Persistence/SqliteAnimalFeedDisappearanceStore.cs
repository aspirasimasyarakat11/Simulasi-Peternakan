using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>Durable immutable history of measured feed refusal, spillage and apparent disappearance.</summary>
    public sealed class SqliteAnimalFeedDisappearanceStore
    {
        private readonly SqliteDatabase _database;
        public SqliteAnimalFeedDisappearanceStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task SaveAsync(string farmId, string referenceCode, FeedDisappearanceRecord record,
            DateTimeOffset recordedAtUtc, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId)) throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (string.IsNullOrWhiteSpace(referenceCode)) throw new ArgumentException("Reference code is required.", nameof(referenceCode));
            if (record == null) throw new ArgumentNullException(nameof(record));
            var eventId = Guid.NewGuid().ToString("D");
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (var insert = connection.CreateCommand())
            {
                insert.Transaction = (SqliteTransaction)transaction;
                insert.CommandText = @"INSERT INTO animal_feed_disappearance_events
                    (disappearance_event_id, farm_id, animal_id, simulation_hour,
                     total_offered_kg_as_fed, total_refused_kg_as_fed, total_spilled_kg_as_fed,
                     total_apparent_disappearance_kg_as_fed, total_apparent_dry_matter_disappearance_kg,
                     total_crude_protein_disappeared_grams, total_metabolizable_energy_disappeared_mj,
                     all_losses_measured, reference_code, recorded_at_utc)
                    VALUES ($id, $farm, $animal, $hour, $offered, $refused, $spilled, $disappearance,
                     $dry, $protein, $energy, $measured, $reference, $recorded)";
                insert.Parameters.AddWithValue("$id", eventId);
                insert.Parameters.AddWithValue("$farm", farmId.Trim());
                insert.Parameters.AddWithValue("$animal", record.AnimalId);
                insert.Parameters.AddWithValue("$hour", record.RecordedAt.TotalHours);
                insert.Parameters.AddWithValue("$offered", record.TotalOfferedKgAsFed);
                insert.Parameters.AddWithValue("$refused", record.TotalRefusedKgAsFed);
                insert.Parameters.AddWithValue("$spilled", record.TotalSpilledKgAsFed);
                insert.Parameters.AddWithValue("$disappearance", record.TotalApparentDisappearanceKgAsFed);
                insert.Parameters.AddWithValue("$dry", record.TotalApparentDryMatterDisappearanceKg);
                insert.Parameters.AddWithValue("$protein", record.TotalCrudeProteinInDisappearedFeedGrams);
                insert.Parameters.AddWithValue("$energy", record.TotalMetabolizableEnergyInDisappearedFeedMj);
                insert.Parameters.AddWithValue("$measured", record.AllRefusalsAndSpillageMeasured ? 1 : 0);
                insert.Parameters.AddWithValue("$reference", referenceCode.Trim());
                insert.Parameters.AddWithValue("$recorded", recordedAtUtc.ToUniversalTime().ToString("O"));
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            foreach (var line in record.Lines)
            {
                await using var insertLine = connection.CreateCommand();
                insertLine.Transaction = (SqliteTransaction)transaction;
                insertLine.CommandText = @"INSERT INTO animal_feed_disappearance_lines
                    (disappearance_event_id, line_number, ingredient_id, offered_kg_as_fed,
                     refused_kg_as_fed, spilled_kg_as_fed, apparent_disappearance_kg_as_fed,
                     apparent_dry_matter_disappearance_kg, crude_protein_disappeared_grams,
                     metabolizable_energy_disappeared_mj, all_losses_measured)
                    VALUES ($id, $line, $ingredient, $offered, $refused, $spilled, $disappearance,
                     $dry, $protein, $energy, $measured)";
                insertLine.Parameters.AddWithValue("$id", eventId);
                insertLine.Parameters.AddWithValue("$line", line.LineNumber);
                insertLine.Parameters.AddWithValue("$ingredient", line.IngredientId);
                insertLine.Parameters.AddWithValue("$offered", line.OfferedKgAsFed);
                insertLine.Parameters.AddWithValue("$refused", line.RefusedKgAsFed);
                insertLine.Parameters.AddWithValue("$spilled", line.SpilledKgAsFed);
                insertLine.Parameters.AddWithValue("$disappearance", line.ApparentDisappearanceKgAsFed);
                insertLine.Parameters.AddWithValue("$dry", line.ApparentDryMatterDisappearanceKg);
                insertLine.Parameters.AddWithValue("$protein", line.CrudeProteinInDisappearedFeedGrams);
                insertLine.Parameters.AddWithValue("$energy", line.MetabolizableEnergyInDisappearedFeedMj);
                insertLine.Parameters.AddWithValue("$measured", line.AllRefusalsAndSpillageMeasured ? 1 : 0);
                await insertLine.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<AnimalFeedDisappearanceSummary>> ReadByAnimalAsync(
            string animalId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(animalId)) throw new ArgumentException("Animal ID is required.", nameof(animalId));
            var results = new List<AnimalFeedDisappearanceSummary>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT disappearance_event_id, farm_id, animal_id, simulation_hour,
                total_offered_kg_as_fed, total_refused_kg_as_fed, total_spilled_kg_as_fed,
                total_apparent_disappearance_kg_as_fed, total_apparent_dry_matter_disappearance_kg,
                total_crude_protein_disappeared_grams, total_metabolizable_energy_disappeared_mj,
                all_losses_measured, reference_code, recorded_at_utc
                FROM animal_feed_disappearance_events WHERE animal_id = $animal
                ORDER BY simulation_hour, disappearance_event_id";
            command.Parameters.AddWithValue("$animal", animalId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                results.Add(new AnimalFeedDisappearanceSummary(reader.GetString(0), reader.GetString(1),
                    reader.GetString(2), reader.GetInt64(3), reader.GetDouble(4), reader.GetDouble(5),
                    reader.GetDouble(6), reader.GetDouble(7), reader.GetDouble(8), reader.GetDouble(9),
                    reader.GetDouble(10), reader.GetInt32(11) == 1, reader.GetString(12),
                    DateTimeOffset.Parse(reader.GetString(13), CultureInfo.InvariantCulture)));
            return results.AsReadOnly();
        }

        /// <summary>Reads only measured disappearance events charged to the specified farm for this animal.</summary>
        public async Task<IReadOnlyList<AnimalFeedDisappearanceSummary>> ReadByAnimalAndFarmAsync(
            string animalId, string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(animalId))
                throw new ArgumentException("Animal ID is required.", nameof(animalId));
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));

            var results = new List<AnimalFeedDisappearanceSummary>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT disappearance_event_id, farm_id, animal_id, simulation_hour,
                total_offered_kg_as_fed, total_refused_kg_as_fed, total_spilled_kg_as_fed,
                total_apparent_disappearance_kg_as_fed, total_apparent_dry_matter_disappearance_kg,
                total_crude_protein_disappeared_grams, total_metabolizable_energy_disappeared_mj,
                all_losses_measured, reference_code, recorded_at_utc
                FROM animal_feed_disappearance_events
                WHERE animal_id = $animal AND farm_id = $farm
                ORDER BY simulation_hour, recorded_at_utc, disappearance_event_id";
            command.Parameters.AddWithValue("$animal", animalId.Trim());
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                results.Add(new AnimalFeedDisappearanceSummary(reader.GetString(0), reader.GetString(1),
                    reader.GetString(2), reader.GetInt64(3), reader.GetDouble(4), reader.GetDouble(5),
                    reader.GetDouble(6), reader.GetDouble(7), reader.GetDouble(8), reader.GetDouble(9),
                    reader.GetDouble(10), reader.GetInt32(11) == 1, reader.GetString(12),
                    DateTimeOffset.Parse(reader.GetString(13), CultureInfo.InvariantCulture)));
            return results.AsReadOnly();
        }

        public async Task<IReadOnlyList<AnimalFeedDisappearanceLineSnapshot>> ReadLinesAsync(
            string eventId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(eventId)) throw new ArgumentException("Event ID is required.", nameof(eventId));
            var results = new List<AnimalFeedDisappearanceLineSnapshot>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT line_number, ingredient_id, offered_kg_as_fed,
                refused_kg_as_fed, spilled_kg_as_fed, apparent_disappearance_kg_as_fed,
                apparent_dry_matter_disappearance_kg, crude_protein_disappeared_grams,
                metabolizable_energy_disappeared_mj, all_losses_measured
                FROM animal_feed_disappearance_lines WHERE disappearance_event_id = $id ORDER BY line_number";
            command.Parameters.AddWithValue("$id", eventId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                results.Add(new AnimalFeedDisappearanceLineSnapshot(reader.GetInt32(0), reader.GetString(1),
                    reader.GetDouble(2), reader.GetDouble(3), reader.GetDouble(4), reader.GetDouble(5),
                    reader.GetDouble(6), reader.GetDouble(7), reader.GetDouble(8), reader.GetInt32(9) == 1));
            return results.AsReadOnly();
        }
    }
}
