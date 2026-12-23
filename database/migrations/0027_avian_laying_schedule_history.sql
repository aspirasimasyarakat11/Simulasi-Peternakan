-- Livestock Dynasty / SQLite schema migration 0027
-- Persist per-bird laying schedules and every scheduled attempt (laid or skipped).
CREATE TABLE IF NOT EXISTS avian_laying_schedules (
    farm_id TEXT NOT NULL,
    dam_id TEXT NOT NULL,
    species_code TEXT NOT NULL CHECK (species_code IN ('chicken', 'duck')),
    next_lay_hour INTEGER NOT NULL CHECK (next_lay_hour >= 0),
    last_attempt_hour INTEGER NULL CHECK (last_attempt_hour IS NULL OR last_attempt_hour >= 0),
    eggs_laid INTEGER NOT NULL DEFAULT 0 CHECK (eggs_laid >= 0),
    attempts_skipped INTEGER NOT NULL DEFAULT 0 CHECK (attempts_skipped >= 0),
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL,
    PRIMARY KEY (farm_id, dam_id),
    UNIQUE (dam_id),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (dam_id) REFERENCES animals(animal_id) ON DELETE RESTRICT,
    CHECK ((eggs_laid + attempts_skipped = 0 AND last_attempt_hour IS NULL) OR
           (eggs_laid + attempts_skipped > 0 AND last_attempt_hour IS NOT NULL))
);

CREATE TABLE IF NOT EXISTS avian_laying_attempts (
    attempt_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    dam_id TEXT NOT NULL,
    species_code TEXT NOT NULL CHECK (species_code IN ('chicken', 'duck')),
    scheduled_hour INTEGER NOT NULL CHECK (scheduled_hour >= 0),
    interval_hours INTEGER NOT NULL CHECK (interval_hours > 0),
    laid INTEGER NOT NULL CHECK (laid IN (0, 1)),
    egg_id TEXT NULL UNIQUE,
    recorded_at_utc TEXT NOT NULL,
    UNIQUE (farm_id, dam_id, scheduled_hour),
    FOREIGN KEY (farm_id, dam_id) REFERENCES avian_laying_schedules(farm_id, dam_id) ON DELETE RESTRICT,
    FOREIGN KEY (egg_id) REFERENCES avian_eggs(egg_id) ON DELETE RESTRICT,
    CHECK ((laid = 1 AND egg_id IS NOT NULL) OR (laid = 0 AND egg_id IS NULL))
);

CREATE INDEX IF NOT EXISTS idx_avian_laying_attempts_dam_time
    ON avian_laying_attempts(dam_id, scheduled_hour);

CREATE TRIGGER IF NOT EXISTS trg_avian_laying_schedule_validate_insert
BEFORE INSERT ON avian_laying_schedules
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals a
        INNER JOIN animal_current_ownership o ON o.animal_id = a.animal_id
        WHERE a.animal_id = NEW.dam_id AND a.species_code = NEW.species_code
          AND a.sex = 1 AND a.birth_time_known = 1
          AND a.birth_hour <= NEW.next_lay_hour AND o.farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'laying schedule dam must be a known-age female of the same species and farm') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_avian_laying_attempt_validate_insert
BEFORE INSERT ON avian_laying_attempts
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM avian_laying_schedules s
        WHERE s.farm_id = NEW.farm_id AND s.dam_id = NEW.dam_id
          AND s.species_code = NEW.species_code
          AND s.next_lay_hour = NEW.scheduled_hour
    ) THEN RAISE(ABORT, 'laying attempt must match the schedule next due time') END;
    SELECT CASE WHEN NEW.laid = 1 AND NOT EXISTS (
        SELECT 1 FROM avian_eggs e
        WHERE e.egg_id = NEW.egg_id AND e.farm_id = NEW.farm_id
          AND e.dam_id = NEW.dam_id AND e.species_code = NEW.species_code
          AND e.laid_hour = NEW.scheduled_hour AND e.status_code = 0
    ) THEN RAISE(ABORT, 'laid attempt must reference its newly persisted egg') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_avian_laying_schedule_validate_update
BEFORE UPDATE ON avian_laying_schedules
BEGIN
    SELECT CASE WHEN NEW.farm_id != OLD.farm_id OR NEW.dam_id != OLD.dam_id
        OR NEW.species_code != OLD.species_code OR NEW.created_at_utc != OLD.created_at_utc
        THEN RAISE(ABORT, 'laying schedule identity is immutable') END;
    SELECT CASE WHEN NEW.last_attempt_hour != OLD.next_lay_hour
        OR NEW.next_lay_hour <= OLD.next_lay_hour
        THEN RAISE(ABORT, 'laying schedule must advance exactly one due attempt') END;
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM avian_laying_attempts a
        WHERE a.farm_id = OLD.farm_id AND a.dam_id = OLD.dam_id
          AND a.scheduled_hour = OLD.next_lay_hour
          AND NEW.next_lay_hour = OLD.next_lay_hour + a.interval_hours
          AND NEW.eggs_laid = OLD.eggs_laid + a.laid
          AND NEW.attempts_skipped = OLD.attempts_skipped + (1 - a.laid)
    ) THEN RAISE(ABORT, 'laying schedule counters and next due time must match the recorded attempt') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_avian_laying_attempt_no_update
BEFORE UPDATE ON avian_laying_attempts
BEGIN
    SELECT RAISE(ABORT, 'laying attempt history is append-only');
END;

CREATE TRIGGER IF NOT EXISTS trg_avian_laying_attempt_no_delete
BEFORE DELETE ON avian_laying_attempts
BEGIN
    SELECT RAISE(ABORT, 'laying attempt history is append-only');
END;

CREATE TRIGGER IF NOT EXISTS trg_avian_laying_schedule_no_delete
BEFORE DELETE ON avian_laying_schedules
BEGIN
    SELECT RAISE(ABORT, 'laying schedule history cannot be deleted');
END;
