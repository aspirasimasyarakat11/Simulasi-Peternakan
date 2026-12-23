-- Livestock Dynasty / SQLite schema migration 0005
-- Longitudinal condition snapshots and explicit clinical observations.
CREATE TABLE IF NOT EXISTS animal_condition_snapshots (
    farm_id TEXT NOT NULL,
    animal_id TEXT NOT NULL,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    live_weight_kg REAL NOT NULL CHECK (live_weight_kg >= 0.001 AND live_weight_kg <= 100000),
    body_condition_score REAL NOT NULL CHECK (body_condition_score >= 0 AND body_condition_score <= 5),
    health_score REAL NOT NULL CHECK (health_score >= 0 AND health_score <= 100),
    hydration_score REAL NOT NULL CHECK (hydration_score >= 0 AND hydration_score <= 100),
    stress_score REAL NOT NULL CHECK (stress_score >= 0 AND stress_score <= 100),
    recorded_at_utc TEXT NOT NULL,
    PRIMARY KEY (animal_id, simulation_hour),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (animal_id) REFERENCES animals(animal_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_condition_farm_hour
    ON animal_condition_snapshots(farm_id, simulation_hour);
CREATE INDEX IF NOT EXISTS idx_condition_animal_time
    ON animal_condition_snapshots(animal_id, simulation_hour);

CREATE TRIGGER IF NOT EXISTS trg_condition_animal_belongs_to_farm
BEFORE INSERT ON animal_condition_snapshots
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals WHERE animal_id = NEW.animal_id AND farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'condition animal must belong to the recording farm') END;
END;
CREATE TRIGGER IF NOT EXISTS trg_condition_no_update
BEFORE UPDATE ON animal_condition_snapshots
BEGIN
    SELECT RAISE(ABORT, 'condition snapshots are append-only');
END;
CREATE TRIGGER IF NOT EXISTS trg_condition_no_delete
BEFORE DELETE ON animal_condition_snapshots
BEGIN
    SELECT RAISE(ABORT, 'condition snapshots are append-only');
END;

CREATE TABLE IF NOT EXISTS animal_health_observations (
    observation_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    animal_id TEXT NOT NULL,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    sign_code TEXT NOT NULL CHECK (length(trim(sign_code)) > 0),
    severity INTEGER NOT NULL CHECK (severity BETWEEN 0 AND 5),
    notes TEXT NULL,
    recorded_by TEXT NULL,
    recorded_at_utc TEXT NOT NULL,
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (animal_id) REFERENCES animals(animal_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_health_observation_animal_time
    ON animal_health_observations(animal_id, simulation_hour);
CREATE INDEX IF NOT EXISTS idx_health_observation_farm_time
    ON animal_health_observations(farm_id, simulation_hour);

CREATE TRIGGER IF NOT EXISTS trg_health_observation_animal_belongs_to_farm
BEFORE INSERT ON animal_health_observations
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals WHERE animal_id = NEW.animal_id AND farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'health observation animal must belong to the recording farm') END;
END;
CREATE TRIGGER IF NOT EXISTS trg_health_observation_no_update
BEFORE UPDATE ON animal_health_observations
BEGIN
    SELECT RAISE(ABORT, 'health observations are append-only');
END;
CREATE TRIGGER IF NOT EXISTS trg_health_observation_no_delete
BEFORE DELETE ON animal_health_observations
BEGIN
    SELECT RAISE(ABORT, 'health observations are append-only');
END;
