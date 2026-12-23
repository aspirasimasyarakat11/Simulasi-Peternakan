-- Livestock Dynasty / SQLite schema migration 0028
-- Immutable farm-scoped mating exposure history for domestic chickens and ducks.
CREATE TABLE IF NOT EXISTS avian_mating_records (
    mating_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    dam_id TEXT NOT NULL,
    sire_id TEXT NOT NULL,
    species_code TEXT NOT NULL CHECK (species_code IN ('chicken','duck')),
    mated_hour INTEGER NOT NULL CHECK (mated_hour >= 0),
    recorded_at_utc TEXT NOT NULL,
    CHECK (dam_id <> sire_id),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (dam_id, species_code) REFERENCES animals(animal_id, species_code) ON DELETE RESTRICT,
    FOREIGN KEY (sire_id, species_code) REFERENCES animals(animal_id, species_code) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_avian_mating_dam_time
    ON avian_mating_records(farm_id, dam_id, mated_hour DESC);
CREATE INDEX IF NOT EXISTS idx_avian_mating_sire_time
    ON avian_mating_records(farm_id, sire_id, mated_hour DESC);

CREATE TRIGGER IF NOT EXISTS trg_avian_mating_validate
BEFORE INSERT ON avian_mating_records
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals dam
        INNER JOIN animal_current_ownership owner ON owner.animal_id = dam.animal_id
        WHERE dam.animal_id = NEW.dam_id AND dam.species_code = NEW.species_code
          AND dam.sex = 1 AND dam.lifecycle_status = 0 AND dam.birth_time_known = 1
          AND dam.birth_hour <= NEW.mated_hour AND owner.farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'mating dam must be a living, mature, farm-owned female of the same avian species') END;
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals sire
        INNER JOIN animal_current_ownership owner ON owner.animal_id = sire.animal_id
        WHERE sire.animal_id = NEW.sire_id AND sire.species_code = NEW.species_code
          AND sire.sex = 2 AND sire.lifecycle_status = 0 AND sire.birth_time_known = 1
          AND sire.birth_hour <= NEW.mated_hour AND owner.farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'mating sire must be a living, farm-owned male of the same avian species') END;
    SELECT CASE WHEN NEW.mated_hour < COALESCE((
        SELECT MAX(mated_hour) FROM avian_mating_records
        WHERE farm_id = NEW.farm_id AND dam_id = NEW.dam_id
    ), 0) THEN RAISE(ABORT, 'mating history must be chronological per dam') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_avian_mating_no_update
BEFORE UPDATE ON avian_mating_records
BEGIN
    SELECT RAISE(ABORT, 'avian mating history is append-only');
END;
CREATE TRIGGER IF NOT EXISTS trg_avian_mating_no_delete
BEFORE DELETE ON avian_mating_records
BEGIN
    SELECT RAISE(ABORT, 'avian mating history is append-only');
END;
