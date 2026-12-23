-- Livestock Dynasty / SQLite schema migration 0019
-- Durable placements for the current non-operational Unity scene blockout buildings.
-- This table is explicitly separate from welfare-certified building blueprints/instances.
CREATE TABLE IF NOT EXISTS prototype_scene_buildings (
    building_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    building_type TEXT NOT NULL CHECK (building_type IN ('barn')),
    position_x REAL NOT NULL CHECK (position_x BETWEEN -1000000 AND 1000000),
    position_y REAL NOT NULL CHECK (position_y BETWEEN -1000000 AND 1000000),
    position_z REAL NOT NULL CHECK (position_z BETWEEN -1000000 AND 1000000),
    rotation_degrees REAL NOT NULL CHECK (rotation_degrees >= 0 AND rotation_degrees < 360),
    placed_hour INTEGER NOT NULL CHECK (placed_hour >= 0),
    purchase_cost_decimal TEXT NOT NULL CHECK (CAST(purchase_cost_decimal AS REAL) >= 0),
    currency_code TEXT NOT NULL CHECK (length(currency_code) = 3),
    reference_code TEXT NOT NULL CHECK (length(trim(reference_code)) > 0),
    is_starter INTEGER NOT NULL CHECK (is_starter IN (0, 1)),
    created_at_utc TEXT NOT NULL,
    UNIQUE (farm_id, reference_code),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_prototype_scene_buildings_farm
    ON prototype_scene_buildings(farm_id, placed_hour, building_id);
