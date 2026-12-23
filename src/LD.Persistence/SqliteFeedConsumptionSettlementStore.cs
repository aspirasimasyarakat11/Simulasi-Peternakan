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
    /// <summary>
    /// Atomically settles one animal feeding event: deducts feed stock, debits farm cash,
    /// and records the immutable event and ration snapshots in one SQLite transaction.
    /// </summary>
    public sealed class SqliteFeedConsumptionSettlementStore
    {
        private const double Epsilon = 0.0000001;
        private readonly SqliteDatabase _database;

        public SqliteFeedConsumptionSettlementStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<PersistedFeedSettlement> RecordFeedingAsync(
            string farmId, string animalId, SimulationTime at, IEnumerable<RationLine> ration,
            string currencyCode, string referenceCode, DateTimeOffset recordedAtUtc,
            CancellationToken cancellationToken = default, Guid? staffAssignmentId = null,
            double? staffBaseWorkUnitsPerHour = null)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (string.IsNullOrWhiteSpace(animalId))
                throw new ArgumentException("Animal ID is required.", nameof(animalId));
            if (ration == null) throw new ArgumentNullException(nameof(ration));
            if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
                throw new ArgumentException("A three-letter currency code is required.", nameof(currencyCode));
            if (string.IsNullOrWhiteSpace(referenceCode))
                throw new ArgumentException("A unique feeding reference code is required.", nameof(referenceCode));
            if (staffAssignmentId.HasValue != staffBaseWorkUnitsPerHour.HasValue)
                throw new ArgumentException("Staff assignment and base work rate must be supplied together.");
            if (staffBaseWorkUnitsPerHour.HasValue &&
                (double.IsNaN(staffBaseWorkUnitsPerHour.Value) || double.IsInfinity(staffBaseWorkUnitsPerHour.Value) || staffBaseWorkUnitsPerHour.Value <= 0))
                throw new ArgumentOutOfRangeException(nameof(staffBaseWorkUnitsPerHour));

            var suppliedLines = ration.ToArray();
            if (suppliedLines.Length == 0 || suppliedLines.Any(x => x == null))
                throw new ArgumentException("Feeding requires at least one non-null ration line.", nameof(ration));
            var lines = suppliedLines.Where(x => x.QuantityKgAsFed > 0).ToArray();
            if (lines.Length == 0)
                throw new ArgumentException("Feeding requires a positive total ration quantity.", nameof(ration));

            double totalQuantity = 0;
            decimal totalCost = 0;
            var required = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var line in lines)
            {
                totalQuantity += line.QuantityKgAsFed;
                if (double.IsNaN(totalQuantity) || double.IsInfinity(totalQuantity))
                    throw new ArgumentOutOfRangeException(nameof(ration), "Total ration quantity must be finite.");
                try
                {
                    totalCost = checked(totalCost + checked((decimal)line.QuantityKgAsFed * line.Ingredient.CostPerKgAsFed));
                }
                catch (OverflowException)
                {
                    throw new ArgumentOutOfRangeException(nameof(ration), "Ration cost exceeds the supported currency range.");
                }

                required.TryGetValue(line.Ingredient.IngredientId, out double existing);
                double combined = existing + line.QuantityKgAsFed;
                if (double.IsNaN(combined) || double.IsInfinity(combined))
                    throw new ArgumentOutOfRangeException(nameof(ration), "Combined ingredient quantity must be finite.");
                required[line.Ingredient.IngredientId] = combined;
            }

            string normalizedFarm = farmId.Trim();
            string normalizedAnimal = animalId.Trim();
            string normalizedCurrency = currencyCode.Trim().ToUpperInvariant();
            string normalizedReference = referenceCode.Trim();
            string eventId = Guid.NewGuid().ToString("D");
            Guid transactionId = Guid.NewGuid();

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            long latestSequence = 0;
            long latestHour = 0;
            decimal currentBalance = 0;
            string persistedCurrency = normalizedCurrency;
            await using (var financeLookup = connection.CreateCommand())
            {
                financeLookup.Transaction = (SqliteTransaction)transaction;
                financeLookup.CommandText = @"SELECT entry_sequence, simulation_hour, balance_after_decimal, currency_code
                    FROM farm_finance_transactions WHERE farm_id = $farm
                    ORDER BY entry_sequence DESC LIMIT 1";
                financeLookup.Parameters.AddWithValue("$farm", normalizedFarm);
                await using var reader = await financeLookup.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    latestSequence = reader.GetInt64(0);
                    latestHour = reader.GetInt64(1);
                    currentBalance = decimal.Parse(reader.GetString(2), CultureInfo.InvariantCulture);
                    persistedCurrency = reader.GetString(3);
                    if (!string.Equals(persistedCurrency, normalizedCurrency, StringComparison.Ordinal))
                        throw new InvalidOperationException("Feeding currency does not match the farm finance ledger.");
                }
                else
                {
                    throw new InvalidOperationException("Farm finance opening balance must be recorded before feeding.");
                }
            }

            if (at.TotalHours < latestHour)
                throw new InvalidOperationException("Feeding finance transactions must be chronological.");
            await using (var feedingTimeCheck = connection.CreateCommand())
            {
                feedingTimeCheck.Transaction = (SqliteTransaction)transaction;
                feedingTimeCheck.CommandText = @"SELECT MAX(simulation_hour)
                    FROM animal_feed_consumption_events WHERE farm_id = $farm";
                feedingTimeCheck.Parameters.AddWithValue("$farm", normalizedFarm);
                object latestFeedingHour = await feedingTimeCheck.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                if (latestFeedingHour != null && latestFeedingHour != DBNull.Value &&
                    at.TotalHours < Convert.ToInt64(latestFeedingHour))
                    throw new InvalidOperationException("Feeding events must be recorded chronologically.");
            }
            if (totalCost > currentBalance)
                throw new InvalidOperationException("Insufficient farm funds for feeding cost.");

            await using (var animalCheck = connection.CreateCommand())
            {
                animalCheck.Transaction = (SqliteTransaction)transaction;
                animalCheck.CommandText = @"SELECT COUNT(*) FROM animal_current_ownership
                    WHERE animal_id = $animal AND farm_id = $farm";
                animalCheck.Parameters.AddWithValue("$animal", normalizedAnimal);
                animalCheck.Parameters.AddWithValue("$farm", normalizedFarm);
                if (Convert.ToInt32(await animalCheck.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false)) != 1)
                    throw new InvalidOperationException("Animal does not belong to the specified farm.");
            }

            double staffHoursForThisFeeding = 0;
            if (staffAssignmentId.HasValue)
            {
                double skillLevel;
                long assignedHour;
                await using (var assignmentCheck = connection.CreateCommand())
                {
                    assignmentCheck.Transaction = (SqliteTransaction)transaction;
                    assignmentCheck.CommandText = @"SELECT skill_level, a.assigned_hour
                        FROM farm_staff_assignments a
                        INNER JOIN farm_staff_members s ON s.staff_id = a.staff_id
                        WHERE a.assignment_id = $assignment AND a.farm_id = $farm
                          AND a.task_code = 'feeding' AND a.ended_hour IS NULL AND s.is_active = 1
                          AND (a.species_code IS NULL OR a.species_code = (SELECT species_code FROM animals WHERE animal_id = $animal))";
                    assignmentCheck.Parameters.AddWithValue("$assignment", staffAssignmentId.Value.ToString("D"));
                    assignmentCheck.Parameters.AddWithValue("$farm", normalizedFarm);
                    assignmentCheck.Parameters.AddWithValue("$animal", normalizedAnimal);
                    await using var assignmentReader = await assignmentCheck.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                    if (!await assignmentReader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        throw new InvalidOperationException("An active feeding assignment for this farm and animal species is required.");
                    skillLevel = assignmentReader.GetDouble(0);
                    assignedHour = assignmentReader.GetInt64(1);
                }
                if (at.TotalHours <= assignedHour)
                    throw new InvalidOperationException("Staff feeding work must occur after the assignment starts.");
                double efficiency = StaffWorkEstimate.EfficiencyFromSkill(skillLevel);
                staffHoursForThisFeeding = 1.0 / (staffBaseWorkUnitsPerHour.Value * efficiency);
                await using var capacityCheck = connection.CreateCommand();
                capacityCheck.Transaction = (SqliteTransaction)transaction;
                capacityCheck.CommandText = @"SELECT COALESCE(SUM(hours_used), 0) FROM farm_staff_task_work
                    WHERE assignment_id = $assignment";
                capacityCheck.Parameters.AddWithValue("$assignment", staffAssignmentId.Value.ToString("D"));
                double alreadyUsed = Convert.ToDouble(await capacityCheck.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);
                double availableHours = at.TotalHours - assignedHour;
                if (alreadyUsed + staffHoursForThisFeeding > availableHours + 0.0000001)
                    throw new InvalidOperationException("Assigned staff does not have enough elapsed work capacity for this feeding.");
            }

            foreach (var item in required.OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                await using var stockUpdate = connection.CreateCommand();
                stockUpdate.Transaction = (SqliteTransaction)transaction;
                stockUpdate.CommandText = @"UPDATE farm_feed_stock
                    SET quantity_kg_as_fed = CASE
                        WHEN quantity_kg_as_fed - $quantity < $epsilon THEN 0
                        ELSE quantity_kg_as_fed - $quantity END,
                        updated_at_utc = $updated
                    WHERE farm_id = $farm AND ingredient_id = $ingredient
                        AND quantity_kg_as_fed + $epsilon >= $quantity";
                stockUpdate.Parameters.AddWithValue("$farm", normalizedFarm);
                stockUpdate.Parameters.AddWithValue("$ingredient", item.Key);
                stockUpdate.Parameters.AddWithValue("$quantity", item.Value);
                stockUpdate.Parameters.AddWithValue("$epsilon", Epsilon);
                stockUpdate.Parameters.AddWithValue("$updated", recordedAtUtc.ToUniversalTime().ToString("O"));
                if (await stockUpdate.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
                    throw new InvalidOperationException("Insufficient feed stock: " + item.Key);
            }

            decimal nextBalance = checked(currentBalance - totalCost);
            if (totalCost > 0)
            {
                await using var financeInsert = connection.CreateCommand();
                financeInsert.Transaction = (SqliteTransaction)transaction;
                financeInsert.CommandText = @"INSERT INTO farm_finance_transactions
                    (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
                     amount_decimal, currency_code, description, reference_code, balance_after_decimal)
                    VALUES ($farm, $sequence, $id, $hour, $type, $amount, $currency,
                            $description, $reference, $balance)";
                financeInsert.Parameters.AddWithValue("$farm", normalizedFarm);
                financeInsert.Parameters.AddWithValue("$sequence", latestSequence + 1);
                financeInsert.Parameters.AddWithValue("$id", transactionId.ToString("D"));
                financeInsert.Parameters.AddWithValue("$hour", at.TotalHours);
                financeInsert.Parameters.AddWithValue("$type", (int)FinanceTransactionType.FeedPurchase);
                financeInsert.Parameters.AddWithValue("$amount", totalCost.ToString(CultureInfo.InvariantCulture));
                financeInsert.Parameters.AddWithValue("$currency", persistedCurrency);
                financeInsert.Parameters.AddWithValue("$description", "Feed consumed by animal " + normalizedAnimal);
                financeInsert.Parameters.AddWithValue("$reference", normalizedReference);
                financeInsert.Parameters.AddWithValue("$balance", nextBalance.ToString(CultureInfo.InvariantCulture));
                await financeInsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await using (var eventInsert = connection.CreateCommand())
            {
                eventInsert.Transaction = (SqliteTransaction)transaction;
                eventInsert.CommandText = @"INSERT INTO animal_feed_consumption_events
                    (feeding_event_id, farm_id, animal_id, simulation_hour, total_quantity_kg_as_fed,
                     total_cost_decimal, currency_code, reference_code, recorded_at_utc)
                    VALUES ($event, $farm, $animal, $hour, $quantity, $cost, $currency, $reference, $recorded)";
                eventInsert.Parameters.AddWithValue("$event", eventId);
                eventInsert.Parameters.AddWithValue("$farm", normalizedFarm);
                eventInsert.Parameters.AddWithValue("$animal", normalizedAnimal);
                eventInsert.Parameters.AddWithValue("$hour", at.TotalHours);
                eventInsert.Parameters.AddWithValue("$quantity", totalQuantity);
                eventInsert.Parameters.AddWithValue("$cost", totalCost.ToString(CultureInfo.InvariantCulture));
                eventInsert.Parameters.AddWithValue("$currency", persistedCurrency);
                eventInsert.Parameters.AddWithValue("$reference", normalizedReference);
                eventInsert.Parameters.AddWithValue("$recorded", recordedAtUtc.ToUniversalTime().ToString("O"));
                await eventInsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            for (int index = 0; index < lines.Length; index++)
            {
                var line = lines[index];
                await using var lineInsert = connection.CreateCommand();
                lineInsert.Transaction = (SqliteTransaction)transaction;
                lineInsert.CommandText = @"INSERT INTO animal_feed_consumption_lines
                    (feeding_event_id, line_number, ingredient_id, quantity_kg_as_fed,
                     dry_matter_fraction, crude_protein_grams_per_kg_dm, metabolizable_energy_mj_per_kg_dm, cost_per_kg_as_fed_decimal)
                    VALUES ($event, $number, $ingredient, $quantity, $dm, $protein, $energy, $cost)";
                lineInsert.Parameters.AddWithValue("$event", eventId);
                lineInsert.Parameters.AddWithValue("$number", index);
                lineInsert.Parameters.AddWithValue("$ingredient", line.Ingredient.IngredientId);
                lineInsert.Parameters.AddWithValue("$quantity", line.QuantityKgAsFed);
                lineInsert.Parameters.AddWithValue("$dm", line.Ingredient.DryMatterFraction);
                lineInsert.Parameters.AddWithValue("$protein", line.Ingredient.CrudeProteinGramsPerKgDm);
                lineInsert.Parameters.AddWithValue("$energy", line.Ingredient.MetabolizableEnergyMjPerKgDm);
                lineInsert.Parameters.AddWithValue("$cost", line.Ingredient.CostPerKgAsFed.ToString(CultureInfo.InvariantCulture));
                await lineInsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            if (staffAssignmentId.HasValue)
            {
                await using var workInsert = connection.CreateCommand();
                workInsert.Transaction = (SqliteTransaction)transaction;
                workInsert.CommandText = @"INSERT INTO farm_staff_task_work
                    (assignment_id, feeding_event_id, simulation_hour, task_code, work_units, hours_used)
                    VALUES ($assignment, $event, $hour, 'feeding', 1, $hours)";
                workInsert.Parameters.AddWithValue("$assignment", staffAssignmentId.Value.ToString("D"));
                workInsert.Parameters.AddWithValue("$event", eventId);
                workInsert.Parameters.AddWithValue("$hour", at.TotalHours);
                workInsert.Parameters.AddWithValue("$hours", staffHoursForThisFeeding);
                await workInsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return new PersistedFeedSettlement(eventId, transactionId, normalizedFarm, normalizedAnimal,
                at, totalQuantity, totalCost, persistedCurrency, normalizedReference, nextBalance);
        }
    }

    public sealed class PersistedFeedSettlement
    {
        public string FeedingEventId { get; }
        public Guid FinanceTransactionId { get; }
        public string FarmId { get; }
        public string AnimalId { get; }
        public SimulationTime RecordedAt { get; }
        public double TotalQuantityKgAsFed { get; }
        public decimal TotalCost { get; }
        public string CurrencyCode { get; }
        public string ReferenceCode { get; }
        public decimal FarmBalanceAfter { get; }

        public PersistedFeedSettlement(string feedingEventId, Guid financeTransactionId, string farmId,
            string animalId, SimulationTime recordedAt, double quantity, decimal cost,
            string currencyCode, string referenceCode, decimal balanceAfter)
        {
            FeedingEventId = feedingEventId;
            FinanceTransactionId = financeTransactionId;
            FarmId = farmId;
            AnimalId = animalId;
            RecordedAt = recordedAt;
            TotalQuantityKgAsFed = quantity;
            TotalCost = cost;
            CurrencyCode = currencyCode;
            ReferenceCode = referenceCode;
            FarmBalanceAfter = balanceAfter;
        }
    }
}