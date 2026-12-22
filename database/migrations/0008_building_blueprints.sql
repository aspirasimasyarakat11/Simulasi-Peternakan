-- Livestock Dynasty / SQLite schema migration 0008
-- Persist reusable default/modified/freeform building blueprints and their cost lines.
CREATE TABLE IF NOT EXISTS building_blueprints (
    blueprint_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    name TEXT NOT NULL CHECK (length(trim(name)) > 0),
    species_code TEXT NOT NULL,
    construction_mode INTEGER NOT NULL CHECK (construction_mode BETWEEN 0 AND 2),
    usable_floor_area_m2 REAL NOT NULL CHECK (usable_floor_area_m2 >= 0),
    feeder_length_cm REAL NOT NULL CHECK (feeder_length_cm >= 0),
    water_access_points INTEGER NOT NULL CHECK (water_access_points >= 0),
    ventilation_score REAL NOT NULL CHECK (ventilation_score BETWEEN 0 AND 100),
    has_dry_bedding INTEGER NOT NULL CHECK (has_dry_bedding IN (0,1)),
    shade_percent REAL NOT NULL CHECK (shade_percent BETWEEN 0 AND 100),
    design_capacity_limit INTEGER NOT NULL CHECK (design_capacity_limit >= 1),
    complexity_surcharge_rate TEXT NOT NULL CHECK (CAST(complexity_surcharge_rate AS REAL) >= 0),
    design_fee TEXT NOT NULL CHECK (CAST(design_fee AS REAL) >= 0),
    saved_at_utc TEXT NOT NULL,
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (species_code) REFERENCES species(species_code) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_building_blueprints_farm_species
    ON building_blueprints(farm_id, species_code);

CREATE TABLE IF NOT EXISTS building_blueprint_materials (
    blueprint_id TEXT NOT NULL,
    line_index INTEGER NOT NULL CHECK (line_index >= 0),
    material_code TEXT NOT NULL CHECK (length(trim(material_code)) > 0),
    quantity_decimal TEXT NOT NULL CHECK (CAST(quantity_decimal AS REAL) > 0),
    unit_cost_decimal TEXT NOT NULL CHECK (CAST(unit_cost_decimal AS REAL) >= 0),
    PRIMARY KEY (blueprint_id, line_index),
    FOREIGN KEY (blueprint_id) REFERENCES building_blueprints(blueprint_id) ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS building_blueprint_labor (
    blueprint_id TEXT NOT NULL,
    line_index INTEGER NOT NULL CHECK (line_index >= 0),
    skill_code TEXT NOT NULL CHECK (length(trim(skill_code)) > 0),
    hours_decimal TEXT NOT NULL CHECK (CAST(hours_decimal AS REAL) >= 0),
    hourly_rate_decimal TEXT NOT NULL CHECK (CAST(hourly_rate_decimal AS REAL) >= 0),
    PRIMARY KEY (blueprint_id, line_index),
    FOREIGN KEY (blueprint_id) REFERENCES building_blueprints(blueprint_id) ON DELETE RESTRICT
);

CREATE TRIGGER IF NOT EXISTS trg_building_blueprint_no_update
BEFORE UPDATE ON building_blueprints
BEGIN
    SELECT RAISE(ABORT, 'saved building blueprints are immutable; save a new version');
END;
CREATE TRIGGER IF NOT EXISTS trg_building_blueprint_no_delete
BEFORE DELETE ON building_blueprints
BEGIN
    SELECT RAISE(ABORT, 'saved building blueprints are immutable');
END;

CREATE TRIGGER IF NOT EXISTS trg_building_material_no_update
BEFORE UPDATE ON building_blueprint_materials
BEGIN
    SELECT RAISE(ABORT, 'saved blueprint material lines are immutable');
END;
CREATE TRIGGER IF NOT EXISTS trg_building_material_no_delete
BEFORE DELETE ON building_blueprint_materials
BEGIN
    SELECT RAISE(ABORT, 'saved blueprint material lines are immutable');
END;

CREATE TRIGGER IF NOT EXISTS trg_building_labor_no_update
BEFORE UPDATE ON building_blueprint_labor
BEGIN
    SELECT RAISE(ABORT, 'saved blueprint labor lines are immutable');
END;
CREATE TRIGGER IF NOT EXISTS trg_building_labor_no_delete
BEFORE DELETE ON building_blueprint_labor
BEGIN
    SELECT RAISE(ABORT, 'saved blueprint labor lines are immutable');
END;
