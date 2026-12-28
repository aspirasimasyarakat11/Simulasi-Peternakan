using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>Immutable SQLite history for individual offered-feed events and their ration snapshots.</summary>
    public sealed class SqliteAnimalFeedConsumptionStore
    {
        private readonly SqliteDatabase _database;
        public SqliteAnimalFeedConsumptionStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task SaveAsync(string farmId, string currencyCode, string referenceCode,
            FeedConsumptionRecord record, DateTimeOffset recordedAtUtc,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId)) throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
                throw new ArgumentException("A three-letter currency code is required.", nameof(currencyCode));
            if (string.IsNullOrWhiteSpace(referenceCode)) throw new ArgumentException("Reference code is required.", nameof(referenceCode));
            if (record == null) throw new ArgumentNullException(nameof(record));
            var eventId = Guid.NewGuid().ToString("D");
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (var insert = connection.CreateCommand())
            {
                insert.Transaction = (SqliteTransaction)transaction;
                insert.CommandText = @"INSERT INTO animal_feed_consumption_events
                    (feeding_event_id, farm_id, animal_id, simulation_hour, total_quantity_kg_as_fed,
                     total_cost_decimal, currency_code, reference_code, recorded_at_utc)
                    VALUES ($event, $farm, $animal, $hour, $quantity, $cost, $currency, $reference, $recorded)";
                insert.Parameters.AddWithValue("$event", eventId);
                insert.Parameters.AddWithValue("$farm", farmId.Trim());
                insert.Parameters.AddWithValue("$animal", record.AnimalId);
                insert.Parameters.AddWithValue("$hour", record.RecordedAt.TotalHours);
                insert.Parameters.AddWithValue("$quantity", record.TotalQuantityKgAsFed);
                insert.Parameters.AddWithValue("$cost", record.TotalCost.ToString(CultureInfo.InvariantCulture));
                insert.Parameters.AddWithValue("$currency", currencyCode.Trim().ToUpperInvariant());
                insert.Parameters.AddWithValue("$reference", referenceCode.Trim());
                insert.Parameters.AddWithValue("$recorded", recordedAtUtc.ToUniversalTime().ToString("O"));
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
            for (var i = 0; i < record.Ration.Count; i++)
            {
                var line = record.Ration[i];
                await using var insertLine = connection.CreateCommand();
                insertLine.Transaction = (SqliteTransaction)transaction;
                insertLine.CommandText = @"INSERT INTO animal_feed_consumption_lines
                    (feeding_event_id, line_number, ingredient_id, quantity_kg_as_fed,
                     dry_matter_fraction, crude_protein_grams_per_kg_dm, metabolizable_energy_mj_per_kg_dm, cost_per_kg_as_fed_decimal)
                    VALUES ($event, $number, $ingredient, $quantity, $dm, $protein, $energy, $cost)";
                insertLine.Parameters.AddWithValue("$event", eventId);
                insertLine.Parameters.AddWithValue("$number", i);
                insertLine.Parameters.AddWithValue("$ingredient", line.Ingredient.IngredientId);
                insertLine.Parameters.AddWithValue("$quantity", line.QuantityKgAsFed);
                insertLine.Parameters.AddWithValue("$dm", line.Ingredient.DryMatterFraction);
                insertLine.Parameters.AddWithValue("$protein", line.Ingredient.CrudeProteinGramsPerKgDm);
                insertLine.Parameters.AddWithValue("$energy", line.Ingredient.MetabolizableEnergyMjPerKgDm);
                insertLine.Parameters.AddWithValue("$cost", line.Ingredient.CostPerKgAsFed.ToString(CultureInfo.InvariantCulture));
                await insertLine.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }


        /// <summary>
        /// Atomically deducts every ingredient in the recorded ration and appends its
        /// immutable feeding event and ration snapshots. A shortage rolls back both.
        /// </summary>
        public async Task ConsumeAndSaveAsync(string farmId, string currencyCode, string referenceCode,
            FeedConsumptionRecord record, DateTimeOffset recordedAtUtc,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId)) throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
                throw new ArgumentException("A three-letter currency code is required.", nameof(currencyCode));
            if (string.IsNullOrWhiteSpace(referenceCode)) throw new ArgumentException("Reference code is required.", nameof(referenceCode));
            if (record == null) throw new ArgumentNullException(nameof(record));

            var required = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var line in record.Ration)
            {
                if (line == null) throw new ArgumentException("Ration cannot contain null lines.", nameof(record));
                required.TryGetValue(line.Ingredient.IngredientId, out double current);
                double total = current + line.QuantityKgAsFed;
                if (double.IsNaN(total) || double.IsInfinity(total))
                    throw new ArgumentOutOfRangeException(nameof(record), "Aggregated ration quantity is not finite.");
                required[line.Ingredient.IngredientId] = total;
            }

            var eventId = Guid.NewGuid().ToString("D");
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            foreach (var item in required.Where(x => x.Value > 0).OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                await using var consume = connection.CreateCommand();
                consume.Transaction = (SqliteTransaction)transaction;
                consume.CommandText = @"UPDATE farm_feed_stock
                    SET quantity_kg_as_fed = CASE
                        WHEN quantity_kg_as_fed - $quantity < 0.0000001 THEN 0
                        ELSE quantity_kg_as_fed - $quantity END,
                        updated_at_utc = $updated
                    WHERE farm_id = $farm AND ingredient_id = $ingredient
                        AND quantity_kg_as_fed + 0.0000001 >= $quantity";
                consume.Parameters.AddWithValue("$farm", farmId.Trim());
                consume.Parameters.AddWithValue("$ingredient", item.Key);
                consume.Parameters.AddWithValue("$quantity", item.Value);
                consume.Parameters.AddWithValue("$updated", DateTimeOffset.UtcNow.ToString("O"));
                if (await consume.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
                    throw new InvalidOperationException("Insufficient feed stock: " + item.Key);
            }

            await using (var insert = connection.CreateCommand())
            {
                insert.Transaction = (SqliteTransaction)transaction;
                insert.CommandText = @"INSERT INTO animal_feed_consumption_events
                    (feeding_event_id, farm_id, animal_id, simulation_hour, total_quantity_kg_as_fed,
                     total_cost_decimal, currency_code, reference_code, recorded_at_utc)
                    VALUES ($event, $farm, $animal, $hour, $quantity, $cost, $currency, $reference, $recorded)";
                insert.Parameters.AddWithValue("$event", eventId);
                insert.Parameters.AddWithValue("$farm", farmId.Trim());
                insert.Parameters.AddWithValue("$animal", record.AnimalId);
                insert.Parameters.AddWithValue("$hour", record.RecordedAt.TotalHours);
                insert.Parameters.AddWithValue("$quantity", record.TotalQuantityKgAsFed);
                insert.Parameters.AddWithValue("$cost", record.TotalCost.ToString(CultureInfo.InvariantCulture));
                insert.Parameters.AddWithValue("$currency", currencyCode.Trim().ToUpperInvariant());
                insert.Parameters.AddWithValue("$reference", referenceCode.Trim());
                insert.Parameters.AddWithValue("$recorded", recordedAtUtc.ToUniversalTime().ToString("O"));
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            for (var i = 0; i < record.Ration.Count; i++)
            {
                var line = record.Ration[i];
                await using var insertLine = connection.CreateCommand();
                insertLine.Transaction = (SqliteTransaction)transaction;
                insertLine.CommandText = @"INSERT INTO animal_feed_consumption_lines
                    (feeding_event_id, line_number, ingredient_id, quantity_kg_as_fed,
                     dry_matter_fraction, crude_protein_grams_per_kg_dm, metabolizable_energy_mj_per_kg_dm, cost_per_kg_as_fed_decimal)
                    VALUES ($event, $number, $ingredient, $quantity, $dm, $protein, $energy, $cost)";
                insertLine.Parameters.AddWithValue("$event", eventId);
                insertLine.Parameters.AddWithValue("$number", i);
                insertLine.Parameters.AddWithValue("$ingredient", line.Ingredient.IngredientId);
                insertLine.Parameters.AddWithValue("$quantity", line.QuantityKgAsFed);
                insertLine.Parameters.AddWithValue("$dm", line.Ingredient.DryMatterFraction);
                insertLine.Parameters.AddWithValue("$protein", line.Ingredient.CrudeProteinGramsPerKgDm);
                insertLine.Parameters.AddWithValue("$energy", line.Ingredient.MetabolizableEnergyMjPerKgDm);
                insertLine.Parameters.AddWithValue("$cost", line.Ingredient.CostPerKgAsFed.ToString(CultureInfo.InvariantCulture));
                await insertLine.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Reads only feeding events charged to the specified farm for this animal.</summary>
        public async Task<IReadOnlyList<AnimalFeedConsumptionSummary>> ReadByAnimalAndFarmAsync(
            string animalId, string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(animalId))
                throw new ArgumentException("Animal ID is required.", nameof(animalId));
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));

            var results = new List<AnimalFeedConsumptionSummary>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT feeding_event_id, farm_id, animal_id, simulation_hour,
                total_quantity_kg_as_fed, total_cost_decimal, currency_code, reference_code, recorded_at_utc
                FROM animal_feed_consumption_events
                WHERE animal_id = $animal AND farm_id = $farm
                ORDER BY simulation_hour, recorded_at_utc, feeding_event_id";
            command.Parameters.AddWithValue("$animal", animalId.Trim());
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                results.Add(new AnimalFeedConsumptionSummary(reader.GetString(0), reader.GetString(1),
                    reader.GetString(2), reader.GetInt64(3), reader.GetDouble(4),
                    decimal.Parse(reader.GetString(5), CultureInfo.InvariantCulture), reader.GetString(6),
                    reader.GetString(7), DateTimeOffset.Parse(reader.GetString(8), CultureInfo.InvariantCulture)));
            return results.AsReadOnly();
        }

        public async Task<IReadOnlyList<AnimalFeedConsumptionLineSnapshot>> ReadRationLinesAsync(
            string eventId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(eventId))
                throw new ArgumentException("Feeding event ID is required.", nameof(eventId));

            var results = new List<AnimalFeedConsumptionLineSnapshot>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT line_number, ingredient_id, quantity_kg_as_fed,
                dry_matter_fraction, crude_protein_grams_per_kg_dm,
                metabolizable_energy_mj_per_kg_dm, cost_per_kg_as_fed_decimal
                FROM animal_feed_consumption_lines
                WHERE feeding_event_id = $event ORDER BY line_number";
            command.Parameters.AddWithValue("$event", eventId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                results.Add(new AnimalFeedConsumptionLineSnapshot(reader.GetInt32(0), reader.GetString(1),
                    reader.GetDouble(2), reader.GetDouble(3), reader.GetDouble(4), reader.GetDouble(5),
                    decimal.Parse(reader.GetString(6), CultureInfo.InvariantCulture)));
            return results.AsReadOnly();
        }

        public async Task<IReadOnlyList<AnimalFeedConsumptionSummary>> ReadByAnimalAsync(
            string animalId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(animalId)) throw new ArgumentException("Animal ID is required.", nameof(animalId));
            var results = new List<AnimalFeedConsumptionSummary>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT feeding_event_id, farm_id, animal_id, simulation_hour,
                total_quantity_kg_as_fed, total_cost_decimal, currency_code, reference_code, recorded_at_utc
                FROM animal_feed_consumption_events WHERE animal_id = $animal ORDER BY simulation_hour, feeding_event_id";
            command.Parameters.AddWithValue("$animal", animalId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                results.Add(new AnimalFeedConsumptionSummary(reader.GetString(0), reader.GetString(1),
                    reader.GetString(2), reader.GetInt64(3), reader.GetDouble(4),
                    decimal.Parse(reader.GetString(5), CultureInfo.InvariantCulture), reader.GetString(6),
                    reader.GetString(7), DateTimeOffset.Parse(reader.GetString(8), CultureInfo.InvariantCulture)));
            return results.AsReadOnly();
        }
    }

    public sealed class AnimalFeedConsumptionSummary
    {
        public string EventId { get; }
        public string FarmId { get; }
        public string AnimalId { get; }
        public long SimulationHour { get; }
        public double TotalQuantityKgAsFed { get; }
        public decimal TotalCost { get; }
        public string CurrencyCode { get; }
        public string ReferenceCode { get; }
        public DateTimeOffset RecordedAtUtc { get; }

        public AnimalFeedConsumptionSummary(string eventId, string farmId, string animalId,
            long simulationHour, double quantity, decimal cost, string currencyCode,
            string referenceCode, DateTimeOffset recordedAtUtc)
        {
            EventId = eventId; FarmId = farmId; AnimalId = animalId;
            SimulationHour = simulationHour; TotalQuantityKgAsFed = quantity;
            TotalCost = cost; CurrencyCode = currencyCode;
            ReferenceCode = referenceCode; RecordedAtUtc = recordedAtUtc;
        }
    }
}
