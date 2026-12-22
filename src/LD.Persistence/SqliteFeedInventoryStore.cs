using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Durable farm feed inventory. Receipts and consumption are atomic per ingredient;
    /// consumption cannot drive stock below zero, even with concurrent callers.
    /// </summary>
    public sealed class SqliteFeedInventoryStore
    {
        private const double Epsilon = 0.0000001;
        private readonly SqliteDatabase _database;

        public SqliteFeedInventoryStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<IReadOnlyList<FeedStock>> GetAllAsync(
            string farmId, CancellationToken cancellationToken = default)
        {
            ValidateFarmId(farmId);
            var stocks = new List<FeedStock>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT ingredient_id, quantity_kg_as_fed
                FROM farm_feed_stock WHERE farm_id = $farm ORDER BY ingredient_id";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                stocks.Add(new FeedStock(reader.GetString(0), reader.GetDouble(1)));
            return stocks.AsReadOnly();
        }

        public async Task<double> GetAvailableAsync(string farmId, string ingredientId,
            CancellationToken cancellationToken = default)
        {
            ValidateFarmId(farmId);
            ValidateIngredientId(ingredientId);
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT quantity_kg_as_fed FROM farm_feed_stock
                WHERE farm_id = $farm AND ingredient_id = $ingredient";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$ingredient", ingredientId.Trim());
            var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            return result == null || result == DBNull.Value ? 0 : Convert.ToDouble(result);
        }

        public async Task ReceiveAsync(string farmId, string ingredientId, double quantityKgAsFed,
            CancellationToken cancellationToken = default)
        {
            ValidateFarmId(farmId);
            ValidateIngredientId(ingredientId);
            ValidatePositiveQuantity(quantityKgAsFed);
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO farm_feed_stock
                (farm_id, ingredient_id, quantity_kg_as_fed, updated_at_utc)
                VALUES ($farm, $ingredient, $quantity, $updated)
                ON CONFLICT(farm_id, ingredient_id) DO UPDATE SET
                    quantity_kg_as_fed = farm_feed_stock.quantity_kg_as_fed + excluded.quantity_kg_as_fed,
                    updated_at_utc = excluded.updated_at_utc";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$ingredient", ingredientId.Trim());
            command.Parameters.AddWithValue("$quantity", quantityKgAsFed);
            command.Parameters.AddWithValue("$updated", DateTimeOffset.UtcNow.ToString("O"));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task ConsumeAsync(string farmId, string ingredientId, double quantityKgAsFed,
            CancellationToken cancellationToken = default)
        {
            ValidateFarmId(farmId);
            ValidateIngredientId(ingredientId);
            ValidatePositiveQuantity(quantityKgAsFed);
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.Transaction = (SqliteTransaction)transaction;
            command.CommandText = @"UPDATE farm_feed_stock
                SET quantity_kg_as_fed = CASE
                    WHEN quantity_kg_as_fed - $quantity < $epsilon THEN 0
                    ELSE quantity_kg_as_fed - $quantity END,
                    updated_at_utc = $updated
                WHERE farm_id = $farm AND ingredient_id = $ingredient
                    AND quantity_kg_as_fed + $epsilon >= $quantity";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$ingredient", ingredientId.Trim());
            command.Parameters.AddWithValue("$quantity", quantityKgAsFed);
            command.Parameters.AddWithValue("$epsilon", Epsilon);
            command.Parameters.AddWithValue("$updated", DateTimeOffset.UtcNow.ToString("O"));
            int changed = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (changed != 1)
                throw new InvalidOperationException("Insufficient feed stock: " + ingredientId.Trim());
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Consumes a complete ration in one transaction. Duplicate ingredient lines are
        /// aggregated first; if any ingredient is short, no stock is changed.
        /// </summary>
        public async Task ConsumeRationAsync(string farmId, IEnumerable<RationLine> ration,
            CancellationToken cancellationToken = default)
        {
            ValidateFarmId(farmId);
            if (ration == null) throw new ArgumentNullException(nameof(ration));
            var required = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var line in ration)
            {
                if (line == null) throw new ArgumentException("Ration cannot contain null lines.", nameof(ration));
                string ingredientId = line.Ingredient.IngredientId;
                required.TryGetValue(ingredientId, out double current);
                double total = current + line.QuantityKgAsFed;
                if (double.IsNaN(total) || double.IsInfinity(total))
                    throw new ArgumentOutOfRangeException(nameof(ration), "Aggregated ration quantity is not finite.");
                required[ingredientId] = total;
            }

            var nonZero = required.Where(x => x.Value > 0).OrderBy(x => x.Key, StringComparer.Ordinal).ToArray();
            if (nonZero.Length == 0) return;

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            foreach (var item in nonZero)
            {
                await using var command = connection.CreateCommand();
                command.Transaction = (SqliteTransaction)transaction;
                command.CommandText = @"UPDATE farm_feed_stock
                    SET quantity_kg_as_fed = CASE
                        WHEN quantity_kg_as_fed - $quantity < $epsilon THEN 0
                        ELSE quantity_kg_as_fed - $quantity END,
                        updated_at_utc = $updated
                    WHERE farm_id = $farm AND ingredient_id = $ingredient
                        AND quantity_kg_as_fed + $epsilon >= $quantity";
                command.Parameters.AddWithValue("$farm", farmId.Trim());
                command.Parameters.AddWithValue("$ingredient", item.Key);
                command.Parameters.AddWithValue("$quantity", item.Value);
                command.Parameters.AddWithValue("$epsilon", Epsilon);
                command.Parameters.AddWithValue("$updated", DateTimeOffset.UtcNow.ToString("O"));
                int changed = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                if (changed != 1)
                    throw new InvalidOperationException("Insufficient feed stock: " + item.Key);
            }
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        private static void ValidateFarmId(string farmId)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
        }

        private static void ValidateIngredientId(string ingredientId)
        {
            if (string.IsNullOrWhiteSpace(ingredientId))
                throw new ArgumentException("Ingredient ID is required.", nameof(ingredientId));
        }

        private static void ValidatePositiveQuantity(double quantity)
        {
            if (double.IsNaN(quantity) || double.IsInfinity(quantity) || quantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be finite and greater than zero.");
        }
    }
}
