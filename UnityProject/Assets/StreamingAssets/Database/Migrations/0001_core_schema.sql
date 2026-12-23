-- Livestock Dynasty / SQLite schema draft 0001
-- Review and test in a disposable database before production use.
PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS schema_migrations (
    migration_id TEXT PRIMARY KEY,
    applied_at_utc TEXT NOT NULL,
    checksum TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS species (
    species_code TEXT PRIMARY KEY,
    display_name TEXT NOT NULL,
    is_playable INTEGER NOT NULL CHECK (is_playable IN (0, 1)),
    module_version INTEGER NOT NULL CHECK (module_version >= 1)
);

CREATE TABLE IF NOT EXISTS farms (
    farm_id TEXT PRIMARY KEY,
    farm_name TEXT NOT NULL,
    created_at_utc TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS breeds (
    breed_id TEXT PRIMARY KEY,
    species_code TEXT NOT NULL,
    display_name TEXT NOT NULL,
    evidence_status TEXT NOT NULL DEFAULT 'unknown'
      CHECK (evidence_status IN ('verified','partial','estimated','unknown','disputed','deprecated')),
    FOREIGN KEY (species_code) REFERENCES species(species_code),
    UNIQUE (breed_id, species_code)
);

CREATE TABLE IF NOT EXISTS animals (
    animal_id TEXT PRIMARY KEY,
    species_code TEXT NOT NULL,
    breed_id TEXT NOT NULL,
    farm_id TEXT NOT NULL,
    sex INTEGER NOT NULL CHECK (sex IN (0,1,2)),
    birth_hour INTEGER NOT NULL CHECK (birth_hour >= 0),
    dam_id TEXT NULL,
    sire_id TEXT NULL,
    lifecycle_status INTEGER NOT NULL DEFAULT 0 CHECK (lifecycle_status IN (0,1,2,3,4)),
    created_at_utc TEXT NOT NULL,
    CHECK (dam_id IS NULL OR dam_id <> animal_id),
    CHECK (sire_id IS NULL OR sire_id <> animal_id),
    CHECK (dam_id IS NULL OR sire_id IS NULL OR dam_id <> sire_id),
    FOREIGN KEY (species_code) REFERENCES species(species_code),
    FOREIGN KEY (breed_id, species_code) REFERENCES breeds(breed_id, species_code),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id),
    UNIQUE (animal_id, species_code),
    FOREIGN KEY (dam_id, species_code) REFERENCES animals(animal_id, species_code) DEFERRABLE INITIALLY DEFERRED,
    FOREIGN KEY (sire_id, species_code) REFERENCES animals(animal_id, species_code) DEFERRABLE INITIALLY DEFERRED
);

CREATE TRIGGER IF NOT EXISTS trg_animal_dam_must_be_female
BEFORE INSERT ON animals WHEN NEW.dam_id IS NOT NULL
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals WHERE animal_id = NEW.dam_id
        AND species_code = NEW.species_code AND sex = 1 AND birth_hour <= NEW.birth_hour
    ) THEN RAISE(ABORT, 'dam must be an older female of the same species') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_animal_sire_must_be_male
BEFORE INSERT ON animals WHEN NEW.sire_id IS NOT NULL
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals WHERE animal_id = NEW.sire_id
        AND species_code = NEW.species_code AND sex = 2 AND birth_hour <= NEW.birth_hour
    ) THEN RAISE(ABORT, 'sire must be an older male of the same species') END;
END;

CREATE INDEX IF NOT EXISTS idx_animals_farm_species_status ON animals(farm_id, species_code, lifecycle_status);
CREATE INDEX IF NOT EXISTS idx_animals_dam ON animals(dam_id);
CREATE INDEX IF NOT EXISTS idx_animals_sire ON animals(sire_id);

CREATE TABLE IF NOT EXISTS animal_events (
    event_id TEXT PRIMARY KEY,
    aggregate_type TEXT NOT NULL,
    aggregate_id TEXT NOT NULL,
    aggregate_sequence INTEGER NOT NULL CHECK (aggregate_sequence >= 1),
    event_type TEXT NOT NULL,
    schema_version INTEGER NOT NULL CHECK (schema_version >= 1),
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    recorded_at_utc TEXT NOT NULL,
    payload_json TEXT NOT NULL,
    UNIQUE (aggregate_type, aggregate_id, aggregate_sequence)
);
CREATE INDEX IF NOT EXISTS idx_animal_events_aggregate_time ON animal_events(aggregate_type, aggregate_id, simulation_hour);

CREATE TABLE IF NOT EXISTS world_clock_state (
    singleton_id INTEGER PRIMARY KEY CHECK (singleton_id = 1),
    total_simulation_hours INTEGER NOT NULL CHECK (total_simulation_hours >= 0),
    real_time_accumulator_seconds REAL NOT NULL DEFAULT 0 CHECK (real_time_accumulator_seconds >= 0),
    clock_model_version INTEGER NOT NULL CHECK (clock_model_version >= 1),
    speed_multiplier REAL NOT NULL DEFAULT 1 CHECK (speed_multiplier >= 0),
    saved_at_utc TEXT NOT NULL DEFAULT '1970-01-01T00:00:00Z'
);

INSERT OR IGNORE INTO species (species_code, display_name, is_playable, module_version) VALUES
 ('cattle','Cattle',1,1), ('chicken','Chicken',1,1), ('goat','Goat',1,1),
 ('sheep','Sheep',1,1), ('pig','Pig',1,1), ('duck','Domestic Duck',1,1), ('horse','Horse',1,1);
