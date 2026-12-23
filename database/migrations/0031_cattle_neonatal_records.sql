-- Initial, observed neonatal management record for individually identified calves.
-- Measurements are stored as observations; no clinical diagnosis or automatic treatment is inferred.
CREATE TABLE IF NOT EXISTS cattle_neonatal_records (
    calf_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    birth_hour INTEGER NOT NULL CHECK (birth_hour >= 0),
    recorded_hour INTEGER NOT NULL CHECK (recorded_hour >= birth_hour),
    birth_weight_kg REAL NULL CHECK (birth_weight_kg IS NULL OR birth_weight_kg > 0),
    vigor_observation_code TEXT NOT NULL
        CHECK (vigor_observation_code IN ('alert', 'weak_observed', 'unresponsive_observed', 'not_assessed')),
    calving_assistance_code TEXT NOT NULL
        CHECK (calving_assistance_code IN ('none_reported', 'assisted_reported', 'surgical_reported', 'unknown')),
    first_standing_hour INTEGER NULL CHECK (first_standing_hour IS NULL OR first_standing_hour >= birth_hour),
    first_colostrum_hour INTEGER NULL CHECK (first_colostrum_hour IS NULL OR first_colostrum_hour >= birth_hour),
    colostrum_volume_ml REAL NULL CHECK (colostrum_volume_ml IS NULL OR colostrum_volume_ml >= 0),
    colostrum_brix_percent REAL NULL CHECK (colostrum_brix_percent IS NULL OR colostrum_brix_percent BETWEEN 0 AND 100),
    notes TEXT NULL CHECK (notes IS NULL OR length(notes) <= 1000),
    created_at_utc TEXT NOT NULL,
    FOREIGN KEY (calf_id) REFERENCES animals(animal_id),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id)
);

CREATE INDEX IF NOT EXISTS idx_cattle_neonatal_farm_hour
    ON cattle_neonatal_records(farm_id, recorded_hour);

CREATE TRIGGER IF NOT EXISTS trg_cattle_neonatal_record_validate
BEFORE INSERT ON cattle_neonatal_records
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals a
        JOIN animal_current_ownership o ON o.animal_id = a.animal_id
        WHERE a.animal_id = NEW.calf_id
          AND a.species_code = 'cattle'
          AND a.birth_time_known = 1
          AND a.birth_hour = NEW.birth_hour
          AND a.birth_hour <= NEW.recorded_hour
          AND o.farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'neonatal record requires a known-birth cattle calf owned by the recording farm') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_cattle_neonatal_record_immutable
BEFORE UPDATE ON cattle_neonatal_records
BEGIN
    SELECT RAISE(ABORT, 'cattle neonatal records are immutable; append a correction event instead');
END;

CREATE TRIGGER IF NOT EXISTS trg_cattle_neonatal_record_no_delete
BEFORE DELETE ON cattle_neonatal_records
BEGIN
    SELECT RAISE(ABORT, 'cattle neonatal records are append-only');
END;
