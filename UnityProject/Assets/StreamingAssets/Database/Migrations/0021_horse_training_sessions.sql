-- Livestock Dynasty / SQLite schema migration 0021
-- Append-only measured horse training history.
CREATE TABLE IF NOT EXISTS horse_training_sessions (
    record_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    horse_id TEXT NOT NULL,
    started_hour INTEGER NOT NULL CHECK (started_hour >= 0),
    ended_hour INTEGER NOT NULL CHECK (ended_hour > started_hour),
    discipline INTEGER NOT NULL CHECK (discipline BETWEEN 0 AND 6),
    intensity INTEGER NOT NULL CHECK (intensity BETWEEN 0 AND 2),
    duration_minutes REAL NOT NULL CHECK (
        duration_minutes > 0 AND duration_minutes = (ended_hour - started_hour) * 60
    ),
    distance_km REAL NULL CHECK (distance_km IS NULL OR distance_km > 0),
    average_heart_rate_bpm REAL NULL CHECK (
        average_heart_rate_bpm IS NULL OR average_heart_rate_bpm > 0
    ),
    trainer_staff_id TEXT NULL,
    notes TEXT NULL,
    recorded_at_utc TEXT NOT NULL,
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (horse_id) REFERENCES animals(animal_id) ON DELETE RESTRICT,
    FOREIGN KEY (trainer_staff_id) REFERENCES farm_staff_members(staff_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_horse_training_farm_time
    ON horse_training_sessions(farm_id, started_hour, horse_id);

CREATE INDEX IF NOT EXISTS idx_horse_training_horse_time
    ON horse_training_sessions(horse_id, started_hour);

CREATE TRIGGER IF NOT EXISTS trg_horse_training_validate_insert
BEFORE INSERT ON horse_training_sessions
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals
        WHERE animal_id = NEW.horse_id
          AND farm_id = NEW.farm_id
          AND species_code = 'horse'
    ) THEN RAISE(ABORT, 'training horse must be a horse owned by the selected farm') END;

    SELECT CASE WHEN NEW.trainer_staff_id IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM farm_staff_members
        WHERE staff_id = NEW.trainer_staff_id AND farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'training trainer must belong to the selected farm') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_horse_training_immutable_update
BEFORE UPDATE ON horse_training_sessions
BEGIN
    SELECT RAISE(ABORT, 'horse training history is append-only');
END;

CREATE TRIGGER IF NOT EXISTS trg_horse_training_immutable_delete
BEFORE DELETE ON horse_training_sessions
BEGIN
    SELECT RAISE(ABORT, 'horse training history is append-only');
END;
