-- Livestock Dynasty / SQLite schema migration 0026
-- Persist avian clutches, individual egg lifecycle state, and immutable lifecycle events.
CREATE TABLE IF NOT EXISTS avian_egg_clutches (
    clutch_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    dam_id TEXT NOT NULL,
    species_code TEXT NOT NULL CHECK (species_code IN ('chicken', 'duck')),
    started_hour INTEGER NOT NULL CHECK (started_hour >= 0),
    created_at_utc TEXT NOT NULL,
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (dam_id) REFERENCES animals(animal_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_avian_egg_clutches_dam_started
    ON avian_egg_clutches(dam_id, started_hour);

CREATE TABLE IF NOT EXISTS avian_eggs (
    egg_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    clutch_id TEXT NOT NULL,
    dam_id TEXT NOT NULL,
    species_code TEXT NOT NULL CHECK (species_code IN ('chicken', 'duck')),
    laid_hour INTEGER NOT NULL CHECK (laid_hour >= 0),
    sire_id TEXT NULL,
    status_code INTEGER NOT NULL CHECK (status_code BETWEEN 0 AND 5),
    incubation_started_hour INTEGER NULL,
    due_hour INTEGER NULL,
    last_candled_hour INTEGER NULL,
    last_embryo_viability INTEGER NULL CHECK (last_embryo_viability IS NULL OR last_embryo_viability IN (0, 1)),
    hatchling_id TEXT NULL,
    outcome_reason TEXT NULL,
    last_event_hour INTEGER NOT NULL CHECK (last_event_hour >= laid_hour),
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL,
    CHECK (status_code NOT IN (1, 3, 4, 5) OR sire_id IS NOT NULL),
    CHECK (status_code NOT IN (2, 5) OR length(trim(COALESCE(outcome_reason, ''))) > 0),
    CHECK (status_code NOT IN (3, 4, 5) OR
        (incubation_started_hour IS NOT NULL AND due_hour IS NOT NULL AND due_hour > incubation_started_hour)),
    CHECK (status_code != 4 OR hatchling_id IS NOT NULL),
    CHECK (status_code != 3 OR last_embryo_viability IS NULL OR last_embryo_viability = 1),
    CHECK (last_embryo_viability IS NULL OR last_candled_hour IS NOT NULL),
    CHECK (last_candled_hour IS NULL OR last_embryo_viability IS NOT NULL),
    CHECK (last_candled_hour IS NULL OR
        (incubation_started_hour IS NOT NULL AND last_candled_hour >= incubation_started_hour
         AND due_hour IS NOT NULL AND last_candled_hour <= due_hour)),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (clutch_id) REFERENCES avian_egg_clutches(clutch_id) ON DELETE RESTRICT,
    FOREIGN KEY (dam_id) REFERENCES animals(animal_id) ON DELETE RESTRICT,
    FOREIGN KEY (sire_id) REFERENCES animals(animal_id) ON DELETE RESTRICT,
    FOREIGN KEY (hatchling_id) REFERENCES animals(animal_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_avian_eggs_farm_status_laid
    ON avian_eggs(farm_id, status_code, laid_hour);

CREATE INDEX IF NOT EXISTS idx_avian_eggs_clutch_laid
    ON avian_eggs(clutch_id, laid_hour, egg_id);

CREATE TABLE IF NOT EXISTS avian_egg_events (
    event_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    egg_id TEXT NOT NULL,
    event_code TEXT NOT NULL CHECK (event_code IN
        ('laid', 'fertilized', 'infertile', 'incubation_started', 'candled', 'hatched', 'failed')),
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    previous_status INTEGER NULL CHECK (previous_status IS NULL OR previous_status BETWEEN 0 AND 5),
    new_status INTEGER NOT NULL CHECK (new_status BETWEEN 0 AND 5),
    sire_id TEXT NULL,
    incubation_started_hour INTEGER NULL,
    due_hour INTEGER NULL,
    last_candled_hour INTEGER NULL,
    last_embryo_viability INTEGER NULL,
    hatchling_id TEXT NULL,
    outcome_reason TEXT NULL,
    recorded_at_utc TEXT NOT NULL,
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (egg_id) REFERENCES avian_eggs(egg_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_avian_egg_events_egg_time
    ON avian_egg_events(egg_id, simulation_hour, event_id);

CREATE TRIGGER IF NOT EXISTS trg_avian_clutch_validate_insert
BEFORE INSERT ON avian_egg_clutches
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals a
        INNER JOIN animal_current_ownership o ON o.animal_id = a.animal_id
        WHERE a.animal_id = NEW.dam_id
          AND a.species_code = NEW.species_code
          AND a.sex = 1
          AND a.birth_time_known = 1
          AND a.birth_hour <= NEW.started_hour
          AND o.farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'avian clutch dam must be a known-age female of the same species and farm') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_avian_egg_validate_insert
BEFORE INSERT ON avian_eggs
BEGIN
    SELECT CASE WHEN NEW.status_code != 0 OR NEW.sire_id IS NOT NULL
        OR NEW.incubation_started_hour IS NOT NULL OR NEW.due_hour IS NOT NULL
        OR NEW.last_candled_hour IS NOT NULL OR NEW.hatchling_id IS NOT NULL
        THEN RAISE(ABORT, 'new avian egg must begin in laid state') END;
    SELECT CASE WHEN NEW.last_event_hour != NEW.laid_hour
        THEN RAISE(ABORT, 'new avian egg event time must equal laid time') END;
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM avian_egg_clutches c
        WHERE c.clutch_id = NEW.clutch_id AND c.farm_id = NEW.farm_id
          AND c.dam_id = NEW.dam_id AND c.species_code = NEW.species_code
          AND NEW.laid_hour >= c.started_hour
    ) THEN RAISE(ABORT, 'avian egg must match its clutch dam, farm, species, and start time') END;
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animal_current_ownership o
        WHERE o.animal_id = NEW.dam_id AND o.farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'avian egg dam must still belong to the clutch farm') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_avian_egg_validate_update
BEFORE UPDATE ON avian_eggs
BEGIN
    SELECT CASE WHEN NEW.egg_id != OLD.egg_id OR NEW.farm_id != OLD.farm_id
        OR NEW.clutch_id != OLD.clutch_id OR NEW.dam_id != OLD.dam_id
        OR NEW.species_code != OLD.species_code OR NEW.laid_hour != OLD.laid_hour
        OR NEW.created_at_utc != OLD.created_at_utc
        THEN RAISE(ABORT, 'avian egg identity and laid facts are immutable') END;
    SELECT CASE WHEN NEW.last_event_hour < OLD.last_event_hour
        THEN RAISE(ABORT, 'avian egg event time cannot move backwards') END;
    SELECT CASE WHEN NOT (
        (OLD.status_code = 0 AND NEW.status_code IN (1, 2)) OR
        (OLD.status_code = 1 AND NEW.status_code = 3) OR
        (OLD.status_code = 3 AND NEW.status_code IN (3, 4, 5))
    ) THEN RAISE(ABORT, 'invalid avian egg lifecycle transition') END;
    SELECT CASE WHEN NEW.status_code = 1 AND NOT EXISTS (
        SELECT 1 FROM animals s
        INNER JOIN animal_current_ownership o ON o.animal_id = s.animal_id
        WHERE s.animal_id = NEW.sire_id AND s.species_code = NEW.species_code
          AND s.sex = 2 AND o.farm_id = NEW.farm_id AND s.animal_id != NEW.dam_id
    ) THEN RAISE(ABORT, 'avian egg sire must be a male of the same species and farm') END;
    SELECT CASE WHEN NEW.status_code IN (3, 4, 5) AND NOT EXISTS (
        SELECT 1 FROM animals s
        INNER JOIN animal_current_ownership o ON o.animal_id = s.animal_id
        WHERE s.animal_id = NEW.sire_id AND s.species_code = NEW.species_code
          AND s.sex = 2 AND o.farm_id = NEW.farm_id AND s.animal_id != NEW.dam_id
    ) THEN RAISE(ABORT, 'incubating egg must have a valid same-farm sire') END;
    SELECT CASE WHEN NEW.status_code = 2 AND length(trim(COALESCE(NEW.outcome_reason, ''))) = 0
        THEN RAISE(ABORT, 'infertile egg requires a reason') END;
    SELECT CASE WHEN NEW.status_code = 3 AND (
        NEW.incubation_started_hour IS NULL OR NEW.due_hour IS NULL
        OR NEW.due_hour <= NEW.incubation_started_hour
    ) THEN RAISE(ABORT, 'incubation requires a positive due interval') END;
    SELECT CASE WHEN OLD.status_code = 1 AND NEW.status_code = 3
        AND NEW.last_event_hour != NEW.incubation_started_hour
        THEN RAISE(ABORT, 'incubation event time must equal incubation start') END;
    SELECT CASE WHEN OLD.status_code = 3 AND NEW.status_code = 3 AND (
        NEW.last_candled_hour IS NULL OR NEW.last_embryo_viability != 1
        OR NEW.last_candled_hour <= COALESCE(OLD.last_candled_hour, OLD.incubation_started_hour - 1)
        OR NEW.last_event_hour != NEW.last_candled_hour
    ) THEN RAISE(ABORT, 'same-state incubation update must be a new viable candling observation') END;
    SELECT CASE WHEN NEW.status_code = 4 AND (
        NEW.hatchling_id IS NULL OR NEW.last_event_hour < NEW.due_hour
        OR NEW.last_embryo_viability = 0 OR NOT EXISTS (
            SELECT 1 FROM animals h
            INNER JOIN animal_current_ownership o ON o.animal_id = h.animal_id
            WHERE h.animal_id = NEW.hatchling_id AND h.species_code = NEW.species_code
              AND h.dam_id = NEW.dam_id AND h.sire_id = NEW.sire_id
              AND h.birth_time_known = 1 AND h.birth_hour = NEW.last_event_hour
              AND o.farm_id = NEW.farm_id
        )
    ) THEN RAISE(ABORT, 'hatched egg requires a same-farm hatchling at or after due time') END;
    SELECT CASE WHEN NEW.status_code = 5 AND (
        length(trim(COALESCE(NEW.outcome_reason, ''))) = 0
        OR NEW.incubation_started_hour IS NULL
        OR (NEW.last_embryo_viability = 0 AND
            (NEW.last_candled_hour IS NULL OR NEW.last_event_hour != NEW.last_candled_hour))
    ) THEN RAISE(ABORT, 'failed incubating egg requires a reason and consistent candling time') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_avian_egg_event_validate_insert
BEFORE INSERT ON avian_egg_events
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM avian_eggs e
        WHERE e.egg_id = NEW.egg_id AND e.farm_id = NEW.farm_id
          AND e.status_code = NEW.new_status
          AND e.last_event_hour = NEW.simulation_hour
    ) THEN RAISE(ABORT, 'avian egg event must match the persisted egg state and event time') END;
    SELECT CASE WHEN NOT (
        (NEW.event_code = 'laid' AND NEW.previous_status IS NULL AND NEW.new_status = 0) OR
        (NEW.event_code = 'fertilized' AND NEW.previous_status = 0 AND NEW.new_status = 1) OR
        (NEW.event_code = 'infertile' AND NEW.previous_status = 0 AND NEW.new_status = 2) OR
        (NEW.event_code = 'incubation_started' AND NEW.previous_status = 1 AND NEW.new_status = 3) OR
        (NEW.event_code = 'candled' AND NEW.previous_status = 3 AND NEW.new_status = 3) OR
        (NEW.event_code = 'hatched' AND NEW.previous_status = 3 AND NEW.new_status = 4) OR
        (NEW.event_code = 'failed' AND NEW.previous_status = 3 AND NEW.new_status = 5)
    ) THEN RAISE(ABORT, 'avian egg event does not match a valid lifecycle transition') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_avian_egg_event_after_insert
AFTER INSERT ON avian_eggs
BEGIN
    INSERT INTO avian_egg_events
        (event_id, farm_id, egg_id, event_code, simulation_hour, previous_status,
         new_status, sire_id, incubation_started_hour, due_hour, last_candled_hour,
         last_embryo_viability, hatchling_id, outcome_reason, recorded_at_utc)
    VALUES
        (lower(hex(randomblob(16))), NEW.farm_id, NEW.egg_id, 'laid', NEW.laid_hour, NULL,
         NEW.status_code, NEW.sire_id, NEW.incubation_started_hour, NEW.due_hour,
         NEW.last_candled_hour, NEW.last_embryo_viability, NEW.hatchling_id,
         NEW.outcome_reason, NEW.created_at_utc);
END;

CREATE TRIGGER IF NOT EXISTS trg_avian_egg_event_after_update
AFTER UPDATE ON avian_eggs
BEGIN
    INSERT INTO avian_egg_events
        (event_id, farm_id, egg_id, event_code, simulation_hour, previous_status,
         new_status, sire_id, incubation_started_hour, due_hour, last_candled_hour,
         last_embryo_viability, hatchling_id, outcome_reason, recorded_at_utc)
    VALUES
        (lower(hex(randomblob(16))), NEW.farm_id, NEW.egg_id,
         CASE
            WHEN OLD.status_code = 0 AND NEW.status_code = 1 THEN 'fertilized'
            WHEN OLD.status_code = 0 AND NEW.status_code = 2 THEN 'infertile'
            WHEN OLD.status_code = 1 AND NEW.status_code = 3 THEN 'incubation_started'
            WHEN OLD.status_code = 3 AND NEW.status_code = 3 THEN 'candled'
            WHEN OLD.status_code = 3 AND NEW.status_code = 4 THEN 'hatched'
            WHEN OLD.status_code = 3 AND NEW.status_code = 5 THEN 'failed'
            ELSE 'failed'
         END,
         NEW.last_event_hour, OLD.status_code, NEW.status_code, NEW.sire_id,
         NEW.incubation_started_hour, NEW.due_hour, NEW.last_candled_hour,
         NEW.last_embryo_viability, NEW.hatchling_id, NEW.outcome_reason,
         NEW.updated_at_utc);
END;

CREATE TRIGGER IF NOT EXISTS trg_avian_egg_event_immutable_update
BEFORE UPDATE ON avian_egg_events
BEGIN
    SELECT RAISE(ABORT, 'avian egg lifecycle events are append-only');
END;

CREATE TRIGGER IF NOT EXISTS trg_avian_egg_event_immutable_delete
BEFORE DELETE ON avian_egg_events
BEGIN
    SELECT RAISE(ABORT, 'avian egg lifecycle events are append-only');
END;

CREATE TRIGGER IF NOT EXISTS trg_avian_egg_clutch_immutable_update
BEFORE UPDATE ON avian_egg_clutches
BEGIN
    SELECT RAISE(ABORT, 'avian egg clutch identity is immutable');
END;

CREATE TRIGGER IF NOT EXISTS trg_avian_egg_clutch_immutable_delete
BEFORE DELETE ON avian_egg_clutches
BEGIN
    SELECT RAISE(ABORT, 'avian egg clutch history is immutable');
END;

CREATE TRIGGER IF NOT EXISTS trg_avian_egg_immutable_delete
BEFORE DELETE ON avian_eggs
BEGIN
    SELECT RAISE(ABORT, 'avian egg lifecycle history is immutable');
END;
