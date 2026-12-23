-- Livestock Dynasty / SQLite schema migration 0004
-- Traceable animal-level production records. Records are append-only.
CREATE TABLE IF NOT EXISTS animal_production_records (
    record_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    animal_id TEXT NOT NULL,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    output_type INTEGER NOT NULL CHECK (output_type BETWEEN 0 AND 6),
    quantity REAL NOT NULL CHECK (quantity > 0 AND quantity < 1.0e15),
    unit_code TEXT NOT NULL CHECK (length(trim(unit_code)) > 0),
    quality_score REAL NOT NULL CHECK (quality_score >= 0 AND quality_score <= 100),
    lot_id TEXT NULL,
    production_stage_code TEXT NULL,
    notes TEXT NULL,
    recorded_at_utc TEXT NOT NULL,
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (animal_id) REFERENCES animals(animal_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_production_farm_time
    ON animal_production_records(farm_id, simulation_hour, output_type);
CREATE INDEX IF NOT EXISTS idx_production_animal_time
    ON animal_production_records(animal_id, simulation_hour);
CREATE INDEX IF NOT EXISTS idx_production_lot
    ON animal_production_records(farm_id, lot_id)
    WHERE lot_id IS NOT NULL;

CREATE TRIGGER IF NOT EXISTS trg_production_animal_belongs_to_farm
BEFORE INSERT ON animal_production_records
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals
        WHERE animal_id = NEW.animal_id AND farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'production animal must belong to the recording farm') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_production_no_update
BEFORE UPDATE ON animal_production_records
BEGIN
    SELECT RAISE(ABORT, 'production records are append-only');
END;

CREATE TRIGGER IF NOT EXISTS trg_production_no_delete
BEFORE DELETE ON animal_production_records
BEGIN
    SELECT RAISE(ABORT, 'production records are append-only');
END;
