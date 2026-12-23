-- Livestock Dynasty / SQLite schema migration 0016
-- Append-only individual treatment, veterinary service, and care-cost ledger.
-- No dosage, prescription, or biological response is inferred by this table.
CREATE TABLE IF NOT EXISTS animal_treatment_events (
    treatment_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    animal_id TEXT NOT NULL,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    treatment_code TEXT NOT NULL CHECK (length(trim(treatment_code)) > 0),
    description TEXT NOT NULL CHECK (length(trim(description)) > 0),
    medication_or_service TEXT NULL,
    provider TEXT NULL,
    cost TEXT NOT NULL,
    currency_code TEXT NOT NULL CHECK (length(trim(currency_code)) = 3),
    outcome_code TEXT NULL,
    notes TEXT NULL,
    recorded_at_utc TEXT NOT NULL,
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (animal_id) REFERENCES animals(animal_id) ON DELETE RESTRICT
);
CREATE INDEX IF NOT EXISTS idx_animal_treatment_animal_time
    ON animal_treatment_events(animal_id, simulation_hour);
CREATE INDEX IF NOT EXISTS idx_animal_treatment_farm_time
    ON animal_treatment_events(farm_id, simulation_hour);
CREATE TRIGGER IF NOT EXISTS trg_animal_treatment_belongs_to_farm
BEFORE INSERT ON animal_treatment_events
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals WHERE animal_id = NEW.animal_id AND farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'treatment animal must belong to the recording farm') END;
END;
CREATE TRIGGER IF NOT EXISTS trg_animal_treatment_no_update
BEFORE UPDATE ON animal_treatment_events
BEGIN SELECT RAISE(ABORT, 'animal treatment events are append-only'); END;
CREATE TRIGGER IF NOT EXISTS trg_animal_treatment_no_delete
BEFORE DELETE ON animal_treatment_events
BEGIN SELECT RAISE(ABORT, 'animal treatment events are append-only'); END;
