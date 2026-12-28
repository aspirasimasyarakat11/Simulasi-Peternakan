-- Livestock Dynasty / SQLite schema migration 0041
-- Append-only, time-scoped animal production classifications with ownership provenance.
CREATE TABLE IF NOT EXISTS animal_production_classification_history (
    classification_id TEXT PRIMARY KEY,
    animal_id TEXT NOT NULL,
    farm_id TEXT NOT NULL,
    animal_class TEXT NOT NULL CHECK (length(trim(animal_class)) > 0),
    production_stage TEXT NOT NULL CHECK (length(trim(production_stage)) > 0),
    effective_simulation_hour INTEGER NOT NULL CHECK (effective_simulation_hour >= 0),
    source_reference TEXT NOT NULL CHECK (length(trim(source_reference)) > 0),
    recorded_by TEXT NOT NULL CHECK (length(trim(recorded_by)) > 0),
    recorded_at_utc TEXT NOT NULL,
    UNIQUE (animal_id, effective_simulation_hour),
    FOREIGN KEY (animal_id) REFERENCES animals(animal_id) ON DELETE RESTRICT,
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT
);
CREATE INDEX IF NOT EXISTS idx_animal_classification_farm_time
    ON animal_production_classification_history(farm_id, effective_simulation_hour, animal_id);
CREATE INDEX IF NOT EXISTS idx_animal_classification_animal_time
    ON animal_production_classification_history(animal_id, effective_simulation_hour DESC);

CREATE TRIGGER IF NOT EXISTS trg_animal_classification_validate
BEFORE INSERT ON animal_production_classification_history
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animal_current_ownership
        WHERE animal_id = NEW.animal_id AND farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'classification must be recorded by the animal current owner') END;
    SELECT CASE WHEN NEW.effective_simulation_hour < COALESCE((
        SELECT MAX(effective_simulation_hour)
        FROM animal_production_classification_history
        WHERE animal_id = NEW.animal_id
    ), 0) THEN RAISE(ABORT, 'animal classifications must be chronological') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_animal_classification_no_update
BEFORE UPDATE ON animal_production_classification_history
BEGIN
    SELECT RAISE(ABORT, 'animal production classification history is append-only');
END;
CREATE TRIGGER IF NOT EXISTS trg_animal_classification_no_delete
BEFORE DELETE ON animal_production_classification_history
BEGIN
    SELECT RAISE(ABORT, 'animal production classification history is append-only');
END;
