-- Append-only, observed neonatal care events for individually identified piglets.
-- Measurements are observations only; this table does not infer diagnoses or treatment.
CREATE TABLE IF NOT EXISTS piglet_neonatal_observations (
    observation_id INTEGER PRIMARY KEY AUTOINCREMENT,
    piglet_id TEXT NOT NULL,
    farm_id TEXT NOT NULL,
    birth_hour INTEGER NOT NULL CHECK (birth_hour >= 0),
    recorded_hour INTEGER NOT NULL CHECK (recorded_hour >= birth_hour),
    birth_weight_kg REAL NULL CHECK (birth_weight_kg IS NULL OR birth_weight_kg > 0),
    vigor_observation_code TEXT NOT NULL
        CHECK (vigor_observation_code IN ('alert', 'weak_observed', 'unresponsive_observed', 'not_assessed')),
    first_colostrum_hour INTEGER NULL
        CHECK (first_colostrum_hour IS NULL OR (first_colostrum_hour >= birth_hour AND first_colostrum_hour <= recorded_hour)),
    colostrum_volume_ml REAL NULL CHECK (colostrum_volume_ml IS NULL OR colostrum_volume_ml >= 0),
    colostrum_brix_percent REAL NULL CHECK (colostrum_brix_percent IS NULL OR colostrum_brix_percent BETWEEN 0 AND 100),
    nursing_dam_id TEXT NULL,
    survival_observation_code TEXT NOT NULL
        CHECK (survival_observation_code IN ('alive_observed', 'deceased_observed', 'unknown')),
    mortality_reason TEXT NULL CHECK (mortality_reason IS NULL OR length(mortality_reason) <= 500),
    notes TEXT NULL CHECK (notes IS NULL OR length(notes) <= 1000),
    created_at_utc TEXT NOT NULL,
    FOREIGN KEY (piglet_id) REFERENCES animals(animal_id),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id),
    FOREIGN KEY (nursing_dam_id) REFERENCES animals(animal_id),
    CHECK ((survival_observation_code = 'deceased_observed' AND mortality_reason IS NOT NULL AND length(trim(mortality_reason)) > 0)
        OR (survival_observation_code <> 'deceased_observed' AND mortality_reason IS NULL))
);

CREATE INDEX IF NOT EXISTS idx_piglet_neonatal_farm_hour
    ON piglet_neonatal_observations(farm_id, recorded_hour, observation_id);
CREATE INDEX IF NOT EXISTS idx_piglet_neonatal_animal_hour
    ON piglet_neonatal_observations(piglet_id, recorded_hour, observation_id);

CREATE TRIGGER IF NOT EXISTS trg_piglet_neonatal_validate
BEFORE INSERT ON piglet_neonatal_observations
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals a
        JOIN animal_current_ownership o ON o.animal_id = a.animal_id
        WHERE a.animal_id = NEW.piglet_id AND a.species_code = 'pig'
          AND a.birth_time_known = 1 AND a.birth_hour = NEW.birth_hour
          AND a.birth_hour <= NEW.recorded_hour AND o.farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'piglet neonatal observation requires a known-birth pig owned by the recording farm') END;
    SELECT CASE WHEN NEW.nursing_dam_id IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM animals n
        JOIN animal_current_ownership o ON o.animal_id = n.animal_id
        WHERE n.animal_id = NEW.nursing_dam_id AND n.species_code = 'pig'
          AND n.sex = 1 AND o.farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'nursing dam must be a female pig owned by the recording farm') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_piglet_neonatal_immutable
BEFORE UPDATE ON piglet_neonatal_observations
BEGIN
    SELECT RAISE(ABORT, 'piglet neonatal observations are immutable; append a correction event instead');
END;

CREATE TRIGGER IF NOT EXISTS trg_piglet_neonatal_no_delete
BEFORE DELETE ON piglet_neonatal_observations
BEGIN
    SELECT RAISE(ABORT, 'piglet neonatal observations are append-only');
END;
