-- Livestock Dynasty / SQLite schema migration 0025
-- Append-only measured post-session recovery observations for horses.
CREATE TABLE IF NOT EXISTS horse_training_recovery_observations (
    observation_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    horse_id TEXT NOT NULL,
    training_record_id TEXT NOT NULL,
    minutes_after_end INTEGER NOT NULL CHECK (minutes_after_end > 0),
    heart_rate_bpm REAL NULL CHECK (heart_rate_bpm IS NULL OR heart_rate_bpm > 0),
    respiration_rate_bpm REAL NULL CHECK (respiration_rate_bpm IS NULL OR respiration_rate_bpm > 0),
    protocol_code TEXT NOT NULL CHECK (length(trim(protocol_code)) BETWEEN 1 AND 80),
    environment_notes TEXT NULL CHECK (environment_notes IS NULL OR length(environment_notes) <= 500),
    notes TEXT NULL CHECK (notes IS NULL OR length(notes) <= 500),
    recorded_at_utc TEXT NOT NULL,
    CHECK (heart_rate_bpm IS NOT NULL OR respiration_rate_bpm IS NOT NULL),
    UNIQUE (training_record_id, protocol_code, minutes_after_end),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (horse_id) REFERENCES animals(animal_id) ON DELETE RESTRICT,
    FOREIGN KEY (training_record_id) REFERENCES horse_training_sessions(record_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_horse_recovery_horse_protocol_time
    ON horse_training_recovery_observations(horse_id, protocol_code, minutes_after_end, recorded_at_utc);

CREATE INDEX IF NOT EXISTS idx_horse_recovery_session_time
    ON horse_training_recovery_observations(training_record_id, minutes_after_end);

CREATE TRIGGER IF NOT EXISTS trg_horse_recovery_validate_insert
BEFORE INSERT ON horse_training_recovery_observations
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM horse_training_sessions s
        WHERE s.record_id = NEW.training_record_id
          AND s.farm_id = NEW.farm_id
          AND s.horse_id = NEW.horse_id
    ) THEN RAISE(ABORT, 'recovery observation must match its horse training session') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_horse_recovery_immutable_update
BEFORE UPDATE ON horse_training_recovery_observations
BEGIN
    SELECT RAISE(ABORT, 'horse recovery observations are append-only');
END;

CREATE TRIGGER IF NOT EXISTS trg_horse_recovery_immutable_delete
BEFORE DELETE ON horse_training_recovery_observations
BEGIN
    SELECT RAISE(ABORT, 'horse recovery observations are append-only');
END;
