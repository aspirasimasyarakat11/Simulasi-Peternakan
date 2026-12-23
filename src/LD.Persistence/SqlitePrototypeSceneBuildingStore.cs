using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Persists the current Unity scene barn blockouts. Purchased barn placement and
    /// construction cash debit are committed in one SQLite transaction. These rows
    /// are not welfare-certified building blueprints or operational livestock housing.
    /// </summary>
    public sealed class SqlitePrototypeSceneBuildingStore
    {
        private readonly SqliteDatabase _database;

        public SqlitePrototypeSceneBuildingStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task<PersistedPrototypeSceneBuilding> EnsureStarterBarnAsync(string farmId,
            double x, double y, double z, double rotationDegrees, SimulationTime at,
            CancellationToken cancellationToken = default)
        {
            ValidateFarm(farmId);
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            PersistedPrototypeSceneBuilding existingBuilding = null;
            await using (var lookup = connection.CreateCommand())
            {
                lookup.Transaction = (SqliteTransaction)transaction;
                lookup.CommandText = @"SELECT building_id, building_type, position_x, position_y, position_z,
                    rotation_degrees, placed_hour, purchase_cost_decimal, currency_code, reference_code, is_starter
                    FROM prototype_scene_buildings WHERE farm_id = $farm AND reference_code = 'starter-barn-01'";
                lookup.Parameters.AddWithValue("$farm", farmId.Trim());
                await using var reader = await lookup.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    existingBuilding = ReadBuilding(reader, farmId.Trim());
            }
            if (existingBuilding != null)
            {
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return existingBuilding;
            }

            var id = Guid.NewGuid();
            const string reference = "starter-barn-01";
            await using (var insert = connection.CreateCommand())
            {
                insert.Transaction = (SqliteTransaction)transaction;
                insert.CommandText = @"INSERT INTO prototype_scene_buildings
                    (building_id, farm_id, building_type, position_x, position_y, position_z,
                     rotation_degrees, placed_hour, purchase_cost_decimal, currency_code,
                     reference_code, is_starter, created_at_utc)
                    VALUES ($id, $farm, 'barn', $x, $y, $z, $rotation, $hour, '0', 'IDR',
                            $reference, 1, $created)";
                insert.Parameters.AddWithValue("$id", id.ToString("D"));
                insert.Parameters.AddWithValue("$farm", farmId.Trim());
                insert.Parameters.AddWithValue("$x", x);
                insert.Parameters.AddWithValue("$y", y);
                insert.Parameters.AddWithValue("$z", z);
                insert.Parameters.AddWithValue("$rotation", NormalizeRotation(rotationDegrees));
                insert.Parameters.AddWithValue("$hour", at.TotalHours);
                insert.Parameters.AddWithValue("$reference", reference);
                insert.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return new PersistedPrototypeSceneBuilding(id, farmId.Trim(), "barn", x, y, z,
                NormalizeRotation(rotationDegrees), at, 0m, "IDR", reference, true);
        }

        public async Task<PersistedPrototypeSceneBuilding> PlacePurchasedBarnAsync(string farmId,
            double x, double y, double z, double rotationDegrees, SimulationTime at,
            decimal cost, string currencyCode, string referenceCode,
            CancellationToken cancellationToken = default)
        {
            ValidateFarm(farmId);
            if (cost <= 0) throw new ArgumentOutOfRangeException(nameof(cost), "Barn construction cost must be positive.");
            if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
                throw new ArgumentException("A three-letter currency code is required.", nameof(currencyCode));
            if (string.IsNullOrWhiteSpace(referenceCode))
                throw new ArgumentException("A unique building purchase reference is required.", nameof(referenceCode));

            string normalizedCurrency = currencyCode.Trim().ToUpperInvariant();
            string normalizedReference = referenceCode.Trim();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            long latestSequence;
            long latestHour;
            decimal currentBalance;
            string persistedCurrency;
            await using (var lookup = connection.CreateCommand())
            {
                lookup.Transaction = (SqliteTransaction)transaction;
                lookup.CommandText = @"SELECT entry_sequence, simulation_hour, balance_after_decimal, currency_code
                    FROM farm_finance_transactions WHERE farm_id = $farm
                    ORDER BY entry_sequence DESC LIMIT 1";
                lookup.Parameters.AddWithValue("$farm", farmId.Trim());
                await using var reader = await lookup.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    throw new InvalidOperationException("Farm opening balance must be recorded before building.");
                latestSequence = reader.GetInt64(0);
                latestHour = reader.GetInt64(1);
                currentBalance = decimal.Parse(reader.GetString(2), CultureInfo.InvariantCulture);
                persistedCurrency = reader.GetString(3);
            }

            if (!string.Equals(persistedCurrency, normalizedCurrency, StringComparison.Ordinal))
                throw new InvalidOperationException("Building purchase currency does not match the farm ledger.");
            if (at.TotalHours < latestHour)
                throw new InvalidOperationException("Building purchase must be chronological.");
            if (cost > currentBalance)
                throw new InvalidOperationException("Insufficient farm funds for barn construction.");

            Guid buildingId = Guid.NewGuid();
            Guid transactionId = Guid.NewGuid();
            decimal nextBalance = checked(currentBalance - cost);
            await using (var financeInsert = connection.CreateCommand())
            {
                financeInsert.Transaction = (SqliteTransaction)transaction;
                financeInsert.CommandText = @"INSERT INTO farm_finance_transactions
                    (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
                     amount_decimal, currency_code, description, reference_code, balance_after_decimal)
                    VALUES ($farm, $sequence, $id, $hour, $type, $amount, $currency,
                            $description, $reference, $balance)";
                financeInsert.Parameters.AddWithValue("$farm", farmId.Trim());
                financeInsert.Parameters.AddWithValue("$sequence", latestSequence + 1);
                financeInsert.Parameters.AddWithValue("$id", transactionId.ToString("D"));
                financeInsert.Parameters.AddWithValue("$hour", at.TotalHours);
                financeInsert.Parameters.AddWithValue("$type", (int)FinanceTransactionType.Construction);
                financeInsert.Parameters.AddWithValue("$amount", cost.ToString(CultureInfo.InvariantCulture));
                financeInsert.Parameters.AddWithValue("$currency", persistedCurrency);
                financeInsert.Parameters.AddWithValue("$description", "Prototype barn blockout placement");
                financeInsert.Parameters.AddWithValue("$reference", normalizedReference);
                financeInsert.Parameters.AddWithValue("$balance", nextBalance.ToString(CultureInfo.InvariantCulture));
                await financeInsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            double normalizedRotation = NormalizeRotation(rotationDegrees);
            await using (var buildingInsert = connection.CreateCommand())
            {
                buildingInsert.Transaction = (SqliteTransaction)transaction;
                buildingInsert.CommandText = @"INSERT INTO prototype_scene_buildings
                    (building_id, farm_id, building_type, position_x, position_y, position_z,
                     rotation_degrees, placed_hour, purchase_cost_decimal, currency_code,
                     reference_code, is_starter, created_at_utc)
                    VALUES ($id, $farm, 'barn', $x, $y, $z, $rotation, $hour, $cost, $currency,
                            $reference, 0, $created)";
                buildingInsert.Parameters.AddWithValue("$id", buildingId.ToString("D"));
                buildingInsert.Parameters.AddWithValue("$farm", farmId.Trim());
                buildingInsert.Parameters.AddWithValue("$x", x);
                buildingInsert.Parameters.AddWithValue("$y", y);
                buildingInsert.Parameters.AddWithValue("$z", z);
                buildingInsert.Parameters.AddWithValue("$rotation", normalizedRotation);
                buildingInsert.Parameters.AddWithValue("$hour", at.TotalHours);
                buildingInsert.Parameters.AddWithValue("$cost", cost.ToString(CultureInfo.InvariantCulture));
                buildingInsert.Parameters.AddWithValue("$currency", persistedCurrency);
                buildingInsert.Parameters.AddWithValue("$reference", normalizedReference);
                buildingInsert.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
                await buildingInsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return new PersistedPrototypeSceneBuilding(buildingId, farmId.Trim(), "barn",
                x, y, z, normalizedRotation, at, cost, persistedCurrency, normalizedReference, false);
        }

        public async Task<IReadOnlyList<PersistedPrototypeSceneBuilding>> ReadByFarmAsync(string farmId,
            CancellationToken cancellationToken = default)
        {
            ValidateFarm(farmId);
            var buildings = new List<PersistedPrototypeSceneBuilding>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT building_id, building_type, position_x, position_y, position_z,
                rotation_degrees, placed_hour, purchase_cost_decimal, currency_code, reference_code, is_starter
                FROM prototype_scene_buildings WHERE farm_id = $farm ORDER BY placed_hour, building_id";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                buildings.Add(ReadBuilding(reader, farmId.Trim()));
            return buildings.AsReadOnly();
        }

        private static PersistedPrototypeSceneBuilding ReadBuilding(SqliteDataReader reader, string farmId)
        {
            return new PersistedPrototypeSceneBuilding(Guid.Parse(reader.GetString(0)), farmId,
                reader.GetString(1), reader.GetDouble(2), reader.GetDouble(3), reader.GetDouble(4),
                reader.GetDouble(5), new SimulationTime(reader.GetInt64(6)),
                decimal.Parse(reader.GetString(7), CultureInfo.InvariantCulture), reader.GetString(8),
                reader.GetString(9), reader.GetInt32(10) == 1);
        }

        private static void ValidateFarm(string farmId)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
        }

        private static double NormalizeRotation(double rotationDegrees)
        {
            if (double.IsNaN(rotationDegrees) || double.IsInfinity(rotationDegrees))
                throw new ArgumentOutOfRangeException(nameof(rotationDegrees));
            double normalized = rotationDegrees % 360.0;
            return normalized < 0 ? normalized + 360.0 : normalized;
        }
    }

    public sealed class PersistedPrototypeSceneBuilding
    {
        public Guid BuildingId { get; }
        public string FarmId { get; }
        public string BuildingType { get; }
        public double PositionX { get; }
        public double PositionY { get; }
        public double PositionZ { get; }
        public double RotationDegrees { get; }
        public SimulationTime PlacedAt { get; }
        public decimal PurchaseCost { get; }
        public string CurrencyCode { get; }
        public string ReferenceCode { get; }
        public bool IsStarter { get; }

        public PersistedPrototypeSceneBuilding(Guid buildingId, string farmId, string buildingType,
            double x, double y, double z, double rotation, SimulationTime placedAt, decimal cost,
            string currencyCode, string referenceCode, bool isStarter)
        {
            BuildingId = buildingId;
            FarmId = farmId;
            BuildingType = buildingType;
            PositionX = x;
            PositionY = y;
            PositionZ = z;
            RotationDegrees = rotation;
            PlacedAt = placedAt;
            PurchaseCost = cost;
            CurrencyCode = currencyCode;
            ReferenceCode = referenceCode;
            IsStarter = isStarter;
        }
    }
}