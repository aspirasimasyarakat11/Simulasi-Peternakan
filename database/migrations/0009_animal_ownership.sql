-- Livestock Dynasty / SQLite schema migration 0009
-- Separate immutable identity/original registration from mutable current ownership.
CREATE TABLE IF NOT EXISTS animal_current_ownership (
    animal_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    FOREIGN KEY (animal_id) REFERENCES animals(animal_id) ON DELETE RESTRICT,
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT
);

INSERT OR IGNORE INTO animal_current_ownership (animal_id, farm_id)
SELECT animal_id, farm_id FROM animals;

CREATE INDEX IF NOT EXISTS idx_current_ownership_farm
    ON animal_current_ownership(farm_id, animal_id);

CREATE TABLE IF NOT EXISTS animal_ownership_transfers (
    transfer_id TEXT PRIMARY KEY,
    animal_id TEXT NOT NULL,
    previous_owner_farm_id TEXT NOT NULL,
    new_owner_farm_id TEXT NOT NULL,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    reference_code TEXT NOT NULL CHECK (length(trim(reference_code)) > 0),
    recorded_at_utc TEXT NOT NULL,
    CHECK (previous_owner_farm_id <> new_owner_farm_id),
    UNIQUE (reference_code),
    FOREIGN KEY (animal_id) REFERENCES animals(animal_id) ON DELETE RESTRICT,
    FOREIGN KEY (previous_owner_farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (new_owner_farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_ownership_transfer_animal_time
    ON animal_ownership_transfers(animal_id, simulation_hour);

CREATE TRIGGER IF NOT EXISTS trg_ownership_transfer_validate
BEFORE INSERT ON animal_ownership_transfers
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animal_current_ownership
        WHERE animal_id = NEW.animal_id AND farm_id = NEW.previous_owner_farm_id
    ) THEN RAISE(ABORT, 'transfer seller must be the current owner') END;
    SELECT CASE WHEN NEW.simulation_hour < COALESCE((
        SELECT MAX(simulation_hour) FROM animal_ownership_transfers
        WHERE animal_id = NEW.animal_id
    ), 0) THEN RAISE(ABORT, 'ownership transfer time must be chronological') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_current_ownership_requires_transfer
BEFORE UPDATE OF farm_id ON animal_current_ownership
WHEN NOT EXISTS (
    SELECT 1 FROM animal_ownership_transfers
    WHERE animal_id = OLD.animal_id
      AND previous_owner_farm_id = OLD.farm_id
      AND new_owner_farm_id = NEW.farm_id
)
BEGIN
    SELECT RAISE(ABORT, 'current ownership can only change through a transfer record');
END;

CREATE TRIGGER IF NOT EXISTS trg_current_ownership_no_delete
BEFORE DELETE ON animal_current_ownership
BEGIN
    SELECT RAISE(ABORT, 'current animal ownership cannot be deleted');
END;

CREATE TRIGGER IF NOT EXISTS trg_ownership_transfer_no_update
BEFORE UPDATE ON animal_ownership_transfers
BEGIN
    SELECT RAISE(ABORT, 'animal ownership transfer history is append-only');
END;
CREATE TRIGGER IF NOT EXISTS trg_ownership_transfer_no_delete
BEFORE DELETE ON animal_ownership_transfers
BEGIN
    SELECT RAISE(ABORT, 'animal ownership transfer history is append-only');
END;

DROP TRIGGER IF EXISTS trg_production_animal_belongs_to_farm;
CREATE TRIGGER trg_production_animal_belongs_to_farm
BEFORE INSERT ON animal_production_records
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animal_current_ownership
        WHERE animal_id = NEW.animal_id AND farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'production animal must belong to the recording farm') END;
END;

DROP TRIGGER IF EXISTS trg_condition_animal_belongs_to_farm;
CREATE TRIGGER trg_condition_animal_belongs_to_farm
BEFORE INSERT ON animal_condition_snapshots
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animal_current_ownership
        WHERE animal_id = NEW.animal_id AND farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'condition animal must belong to the recording farm') END;
END;

DROP TRIGGER IF EXISTS trg_health_observation_animal_belongs_to_farm;
CREATE TRIGGER trg_health_observation_animal_belongs_to_farm
BEFORE INSERT ON animal_health_observations
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animal_current_ownership
        WHERE animal_id = NEW.animal_id AND farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'health observation animal must belong to the recording farm') END;
END;

DROP TRIGGER IF EXISTS trg_horse_race_horse_owner;
CREATE TRIGGER trg_horse_race_horse_owner
BEFORE INSERT ON horse_race_results
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals a
        INNER JOIN animal_current_ownership o ON o.animal_id = a.animal_id
        WHERE a.animal_id = NEW.horse_id AND a.species_code = 'horse'
          AND o.farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'race result horse must belong to the recording farm') END;
END;
