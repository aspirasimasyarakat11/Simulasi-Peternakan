using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>Stores measured feed composition and the source used to enter it.</summary>
    public sealed class SqliteFeedIngredientStore
    {
        private readonly SqliteDatabase _database;

        public SqliteFeedIngredientStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task UpsertAsync(string farmId, FeedIngredient ingredient, string currencyCode,
            string sourceReference, DateTimeOffset updatedAtUtc, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (ingredient == null) throw new ArgumentNullException(nameof(ingredient));
            if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
                throw new ArgumentException("A three-letter currency code is required.", nameof(currencyCode));
            if (string.IsNullOrWhiteSpace(sourceReference))
                throw new ArgumentException("Feed analysis source reference is required.", nameof(sourceReference));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO farm_feed_ingredient_profiles
                (farm_id, ingredient_id, dry_matter_fraction, metabolizable_energy_mj_per_kg_dm,
                 crude_protein_grams_per_kg_dm, crude_fiber_grams_per_kg_dm,
                 calcium_grams_per_kg_dm, phosphorus_grams_per_kg_dm,
                 cost_per_kg_as_fed_decimal, currency_code, source_reference, updated_at_utc)
                VALUES ($farm, $ingredient, $dm, $energy, $protein, $fiber, $calcium, $phosphorus,
                        $cost, $currency, $source, $updated)
                ON CONFLICT(farm_id, ingredient_id) DO UPDATE SET
                    dry_matter_fraction = excluded.dry_matter_fraction,
                    metabolizable_energy_mj_per_kg_dm = excluded.metabolizable_energy_mj_per_kg_dm,
                    crude_protein_grams_per_kg_dm = excluded.crude_protein_grams_per_kg_dm,
                    crude_fiber_grams_per_kg_dm = excluded.crude_fiber_grams_per_kg_dm,
                    calcium_grams_per_kg_dm = excluded.calcium_grams_per_kg_dm,
                    phosphorus_grams_per_kg_dm = excluded.phosphorus_grams_per_kg_dm,
                    cost_per_kg_as_fed_decimal = excluded.cost_per_kg_as_fed_decimal,
                    currency_code = excluded.currency_code,
                    source_reference = excluded.source_reference,
                    updated_at_utc = excluded.updated_at_utc";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$ingredient", ingredient.IngredientId);
            command.Parameters.AddWithValue("$dm", ingredient.DryMatterFraction);
            command.Parameters.AddWithValue("$energy", ingredient.MetabolizableEnergyMjPerKgDm);
            command.Parameters.AddWithValue("$protein", ingredient.CrudeProteinGramsPerKgDm);
            command.Parameters.AddWithValue("$fiber", ingredient.CrudeFiberGramsPerKgDm);
            command.Parameters.AddWithValue("$calcium", ingredient.CalciumGramsPerKgDm);
            command.Parameters.AddWithValue("$phosphorus", ingredient.PhosphorusGramsPerKgDm);
            command.Parameters.AddWithValue("$cost", ingredient.CostPerKgAsFed.ToString(CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$currency", currencyCode.Trim().ToUpperInvariant());
            command.Parameters.AddWithValue("$source", sourceReference.Trim());
            command.Parameters.AddWithValue("$updated", updatedAtUtc.ToUniversalTime().ToString("O"));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<PersistedFeedIngredient>> ReadAllAsync(string farmId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var result = new List<PersistedFeedIngredient>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT ingredient_id, dry_matter_fraction,
                metabolizable_energy_mj_per_kg_dm, crude_protein_grams_per_kg_dm,
                crude_fiber_grams_per_kg_dm, calcium_grams_per_kg_dm, phosphorus_grams_per_kg_dm,
                cost_per_kg_as_fed_decimal, currency_code, source_reference, updated_at_utc
                FROM farm_feed_ingredient_profiles WHERE farm_id = $farm ORDER BY ingredient_id";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var ingredient = new FeedIngredient(reader.GetString(0), reader.GetDouble(1),
                    reader.GetDouble(2), reader.GetDouble(3), reader.GetDouble(4),
                    reader.GetDouble(5), reader.GetDouble(6),
                    decimal.Parse(reader.GetString(7), CultureInfo.InvariantCulture));
                result.Add(new PersistedFeedIngredient(ingredient, reader.GetString(8),
                    reader.GetString(9), DateTimeOffset.Parse(reader.GetString(10), CultureInfo.InvariantCulture)));
            }
            return result.AsReadOnly();
        }
    }

    public sealed class PersistedFeedIngredient
    {
        public FeedIngredient Ingredient { get; }
        public string CurrencyCode { get; }
        public string SourceReference { get; }
        public DateTimeOffset UpdatedAtUtc { get; }

        public PersistedFeedIngredient(FeedIngredient ingredient, string currencyCode,
            string sourceReference, DateTimeOffset updatedAtUtc)
        {
            Ingredient = ingredient ?? throw new ArgumentNullException(nameof(ingredient));
            CurrencyCode = currencyCode;
            SourceReference = sourceReference;
            UpdatedAtUtc = updatedAtUtc.ToUniversalTime();
        }
    }
}