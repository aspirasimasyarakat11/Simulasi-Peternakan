-- Livestock Dynasty / SQLite schema migration 0011
-- Persist placed building instances and immutable construction/condition history.
CREATE TABLE IF NOT EXISTS farm_building_instances (
    instance_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    blueprint_id TEXT NOT NULL,
    position_x REAL NOT NULL CHECK (position_x BETWEEN -1000000 AND 1000000),
    position_z REAL NOT NULL CHECK (position_z BETWEEN -1000000 AND 1000000),
    rotation_degrees REAL NOT NULL CHECK (rotation_degrees >= 0 AND rotation_degrees < 360),
    construction_progress REAL NOT NULL CHECK (construction_progress BETWEEN 0 AND 100),
    structural_condition REAL NOT NULL CHECK (structural_condition BETWEEN 0 AND 100),
    is_operational INTEGER NOT NULL CHECK (is_operational IN (0,1)),
    placed_hour INTEGER NOT NULL CHECK (placed_hour >= 0),
    last_updated_hour INTEGER NOT NULL CHECK (last_updated_hour >= placed_hour),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (blueprint_id) REFERENCES building_blueprints(blueprint_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_building_instances_farm
    ON farm_building_instances(farm_id, placed_hour);

CREATE TABLE IF NOT EXISTS farm_building_state_history (
    instance_id TEXT NOT NULL,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    construction_progress REAL NOT NULL CHECK (construction_progress BETWEEN 0 AND 100),
    structural_condition REAL NOT NULL CHECK (structural_condition BETWEEN 0 AND 100),
    is_operational INTEGER NOT NULL CHECK (is_operational IN (0,1)),
    notes TEXT NULL,
    PRIMARY KEY (instance_id, simulation_hour),
    FOREIGN KEY (instance_id) REFERENCES farm_building_instances(instance_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_building_history_hour
    ON farm_building_state_history(instance_id, simulation_hour);

CREATE TRIGGER IF NOT EXISTS trg_building_instance_blueprint_owner
BEFORE INSERT ON farm_building_instances
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM building_blueprints
        WHERE blueprint_id = NEW.blueprint_id AND farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'building blueprint must belong to the constructing farm') END;
    SELECT CASE WHEN NEW.is_operational = 1 AND
        (NEW.construction_progress < 100 OR NEW.structural_condition <= 0)
        THEN RAISE(ABORT, 'building cannot operate before completion or with zero condition') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_building_instance_validate_update
BEFORE UPDATE ON farm_building_instances
BEGIN
    SELECT CASE WHEN NEW.instance_id <> OLD.instance_id OR NEW.farm_id <> OLD.farm_id
        OR NEW.blueprint_id <> OLD.blueprint_id OR NEW.placed_hour <> OLD.placed_hour
        OR NEW.position_x <> OLD.position_x OR NEW.position_z <> OLD.position_z
        OR NEW.rotation_degrees <> OLD.rotation_degrees
        THEN RAISE(ABORT, 'building identity and placement are immutable') END;
    SELECT CASE WHEN NEW.last_updated_hour < OLD.last_updated_hour
        THEN RAISE(ABORT, 'building state updates must be chronological') END;
    SELECT CASE WHEN NEW.construction_progress < OLD.construction_progress
        THEN RAISE(ABORT, 'construction progress cannot move backwards') END;
    SELECT CASE WHEN NEW.is_operational = 1 AND
        (NEW.construction_progress < 100 OR NEW.structural_condition <= 0)
        THEN RAISE(ABORT, 'building cannot operate before completion or with zero condition') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_building_instance_initial_history
AFTER INSERT ON farm_building_instances
BEGIN
    INSERT INTO farm_building_state_history
        (instance_id, simulation_hour, construction_progress, structural_condition, is_operational, notes)
    VALUES (NEW.instance_id, NEW.placed_hour, NEW.construction_progress,
            NEW.structural_condition, NEW.is_operational, 'Initial placement');
END;

CREATE TRIGGER IF NOT EXISTS trg_building_instance_history
AFTER UPDATE ON farm_building_instances
WHEN NEW.last_updated_hour > OLD.last_updated_hour
   OR NEW.construction_progress <> OLD.construction_progress
   OR NEW.structural_condition <> OLD.structural_condition
   OR NEW.is_operational <> OLD.is_operational
BEGIN
    INSERT INTO farm_building_state_history
        (instance_id, simulation_hour, construction_progress, structural_condition, is_operational, notes)
    VALUES (NEW.instance_id, NEW.last_updated_hour, NEW.construction_progress,
            NEW.structural_condition, NEW.is_operational, 'Building state updated');
END;

CREATE TRIGGER IF NOT EXISTS trg_building_history_no_update
BEFORE UPDATE ON farm_building_state_history
BEGIN
    SELECT RAISE(ABORT, 'building state history is append-only');
END;
CREATE TRIGGER IF NOT EXISTS trg_building_history_no_delete
BEFORE DELETE ON farm_building_state_history
BEGIN
    SELECT RAISE(ABORT, 'building state history is append-only');
END;
