using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Species;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>Stores immutable farm-owned building blueprints with material and labor estimates.</summary>
    public sealed class SqliteBuildingBlueprintStore
    {
        private readonly SqliteDatabase _database;

        public SqliteBuildingBlueprintStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task SaveAsync(string farmId, BuildingBlueprint blueprint,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (blueprint == null) throw new ArgumentNullException(nameof(blueprint));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (var insert = connection.CreateCommand())
            {
                insert.Transaction = (SqliteTransaction)transaction;
                insert.CommandText = @"INSERT INTO building_blueprints
                    (blueprint_id, farm_id, name, species_code, construction_mode,
                     usable_floor_area_m2, feeder_length_cm, water_access_points,
                     ventilation_score, has_dry_bedding, shade_percent, design_capacity_limit,
                     complexity_surcharge_rate, design_fee, saved_at_utc)
                    VALUES ($id, $farm, $name, $species, $mode, $area, $feeder, $water,
                            $ventilation, $bedding, $shade, $capacity, $surcharge, $fee, $saved)";
                insert.Parameters.AddWithValue("$id", blueprint.BlueprintId.ToString("D"));
                insert.Parameters.AddWithValue("$farm", farmId.Trim());
                insert.Parameters.AddWithValue("$name", blueprint.Name);
                insert.Parameters.AddWithValue("$species", blueprint.SpeciesCode);
                insert.Parameters.AddWithValue("$mode", (int)blueprint.Mode);
                insert.Parameters.AddWithValue("$area", blueprint.UsableFloorAreaM2);
                insert.Parameters.AddWithValue("$feeder", blueprint.FeederLengthCm);
                insert.Parameters.AddWithValue("$water", blueprint.WaterAccessPoints);
                insert.Parameters.AddWithValue("$ventilation", blueprint.VentilationScore);
                insert.Parameters.AddWithValue("$bedding", blueprint.HasDryBedding ? 1 : 0);
                insert.Parameters.AddWithValue("$shade", blueprint.ShadePercent);
                insert.Parameters.AddWithValue("$capacity", blueprint.DesignCapacityLimit);
                insert.Parameters.AddWithValue("$surcharge", blueprint.ComplexitySurchargeRate.ToString(CultureInfo.InvariantCulture));
                insert.Parameters.AddWithValue("$fee", blueprint.DesignFee.ToString(CultureInfo.InvariantCulture));
                insert.Parameters.AddWithValue("$saved", DateTimeOffset.UtcNow.ToString("O"));
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            for (int i = 0; i < blueprint.Materials.Count; i++)
            {
                var line = blueprint.Materials[i];
                await using var insert = connection.CreateCommand();
                insert.Transaction = (SqliteTransaction)transaction;
                insert.CommandText = @"INSERT INTO building_blueprint_materials
                    (blueprint_id, line_index, material_code, quantity_decimal, unit_cost_decimal)
                    VALUES ($id, $index, $code, $quantity, $cost)";
                insert.Parameters.AddWithValue("$id", blueprint.BlueprintId.ToString("D"));
                insert.Parameters.AddWithValue("$index", i);
                insert.Parameters.AddWithValue("$code", line.MaterialCode);
                insert.Parameters.AddWithValue("$quantity", line.Quantity.ToString(CultureInfo.InvariantCulture));
                insert.Parameters.AddWithValue("$cost", line.UnitCost.ToString(CultureInfo.InvariantCulture));
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            for (int i = 0; i < blueprint.Labor.Count; i++)
            {
                var line = blueprint.Labor[i];
                await using var insert = connection.CreateCommand();
                insert.Transaction = (SqliteTransaction)transaction;
                insert.CommandText = @"INSERT INTO building_blueprint_labor
                    (blueprint_id, line_index, skill_code, hours_decimal, hourly_rate_decimal)
                    VALUES ($id, $index, $skill, $hours, $rate)";
                insert.Parameters.AddWithValue("$id", blueprint.BlueprintId.ToString("D"));
                insert.Parameters.AddWithValue("$index", i);
                insert.Parameters.AddWithValue("$skill", line.SkillCode);
                insert.Parameters.AddWithValue("$hours", line.Hours.ToString(CultureInfo.InvariantCulture));
                insert.Parameters.AddWithValue("$rate", line.HourlyRate.ToString(CultureInfo.InvariantCulture));
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<PersistedBuildingBlueprint>> GetByFarmAsync(
            string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var ids = new List<Guid>();
            await using (var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = @"SELECT blueprint_id FROM building_blueprints
                    WHERE farm_id = $farm ORDER BY name, blueprint_id";
                command.Parameters.AddWithValue("$farm", farmId.Trim());
                await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    ids.Add(Guid.Parse(reader.GetString(0)));
            }

            var results = new List<PersistedBuildingBlueprint>(ids.Count);
            foreach (var id in ids)
            {
                var blueprint = await GetAsync(farmId, id, cancellationToken).ConfigureAwait(false);
                if (blueprint != null) results.Add(blueprint);
            }
            return results.AsReadOnly();
        }

        public async Task<PersistedBuildingBlueprint> GetAsync(string farmId, Guid blueprintId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            string name;
            string species;
            ConstructionMode mode;
            double area, feeder, ventilation, shade;
            int water, capacity, bedding;
            decimal surcharge, fee;
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = @"SELECT name, species_code, construction_mode,
                    usable_floor_area_m2, feeder_length_cm, water_access_points, ventilation_score,
                    has_dry_bedding, shade_percent, design_capacity_limit,
                    complexity_surcharge_rate, design_fee
                    FROM building_blueprints WHERE farm_id = $farm AND blueprint_id = $id";
                command.Parameters.AddWithValue("$farm", farmId.Trim());
                command.Parameters.AddWithValue("$id", blueprintId.ToString("D"));
                await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) return null;
                name = reader.GetString(0);
                species = reader.GetString(1);
                mode = (ConstructionMode)reader.GetInt32(2);
                area = reader.GetDouble(3);
                feeder = reader.GetDouble(4);
                water = reader.GetInt32(5);
                ventilation = reader.GetDouble(6);
                bedding = reader.GetInt32(7);
                shade = reader.GetDouble(8);
                capacity = reader.GetInt32(9);
                surcharge = decimal.Parse(reader.GetString(10), CultureInfo.InvariantCulture);
                fee = decimal.Parse(reader.GetString(11), CultureInfo.InvariantCulture);
            }

            var materials = new List<ConstructionMaterialLine>();
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = @"SELECT material_code, quantity_decimal, unit_cost_decimal
                    FROM building_blueprint_materials WHERE blueprint_id = $id ORDER BY line_index";
                command.Parameters.AddWithValue("$id", blueprintId.ToString("D"));
                await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    materials.Add(new ConstructionMaterialLine(reader.GetString(0),
                        decimal.Parse(reader.GetString(1), CultureInfo.InvariantCulture),
                        decimal.Parse(reader.GetString(2), CultureInfo.InvariantCulture)));
            }

            var labor = new List<ConstructionLaborLine>();
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = @"SELECT skill_code, hours_decimal, hourly_rate_decimal
                    FROM building_blueprint_labor WHERE blueprint_id = $id ORDER BY line_index";
                command.Parameters.AddWithValue("$id", blueprintId.ToString("D"));
                await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    labor.Add(new ConstructionLaborLine(reader.GetString(0),
                        decimal.Parse(reader.GetString(1), CultureInfo.InvariantCulture),
                        decimal.Parse(reader.GetString(2), CultureInfo.InvariantCulture)));
            }

            var blueprint = new BuildingBlueprint(blueprintId, name, species, mode, area, feeder,
                water, ventilation, bedding == 1, shade, capacity, materials, labor, surcharge, fee);
            return new PersistedBuildingBlueprint(farmId.Trim(), blueprint);
        }
    }
}
