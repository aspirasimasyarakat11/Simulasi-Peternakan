-- Livestock Dynasty / SQLite schema migration 0020
-- Manual care-attention flags are player observations, not diagnoses or clinical assessments.
CREATE TABLE IF NOT EXISTS animal_care_attention_events (
    event_id TEXT PRIMARY KEY,
    animal_id TEXT NOT NULL,
    farm_id TEXT NOT NULL,
    is_flagged INTEGER NOT NULL CHECK (is_flagged IN (0, 1)),
    note TEXT,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    reference_code TEXT NOT NULL CHECK (length(trim(reference_code)) > 0),
    recorded_at_utc TEXT NOT NULL,
    UNIQUE (farm_id, reference_code),
    FOREIGN KEY (animal_id) REFERENCES animals(animal_id) ON DELETE RESTRICT,
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_animal_care_attention_events_animal_time
    ON animal_care_attention_events(animal_id, simulation_hour);

CREATE TABLE IF NOT EXISTS animal_care_attention_state (
    animal_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    is_flagged INTEGER NOT NULL CHECK (is_flagged IN (0, 1)),
    note TEXT,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    updated_at_utc TEXT NOT NULL,
    FOREIGN KEY (animal_id) REFERENCES animals(animal_id) ON DELETE RESTRICT,
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_animal_care_attention_state_farm
    ON animal_care_attention_state(farm_id, is_flagged, animal_id);

CREATE TRIGGER IF NOT EXISTS trg_animal_care_attention_event_owner
BEFORE INSERT ON animal_care_attention_events
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animal_current_ownership
        WHERE animal_id = NEW.animal_id AND farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'care flag animal must belong to the recording farm') END;
    SELECT CASE WHEN NEW.simulation_hour < COALESCE((
        SELECT MAX(simulation_hour) FROM animal_care_attention_events
        WHERE animal_id = NEW.animal_id
    ), 0) THEN RAISE(ABORT, 'care flag events must be chronological') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_animal_care_attention_state_insert
BEFORE INSERT ON animal_care_attention_state
WHEN NOT EXISTS (
    SELECT 1 FROM animal_care_attention_events
    WHERE animal_id = NEW.animal_id AND farm_id = NEW.farm_id
      AND is_flagged = NEW.is_flagged AND simulation_hour = NEW.simulation_hour
      AND COALESCE(note, '') = COALESCE(NEW.note, '')
)
BEGIN
    SELECT RAISE(ABORT, 'care flag state requires an event record');
END;

CREATE TRIGGER IF NOT EXISTS trg_animal_care_attention_state_update
BEFORE UPDATE ON animal_care_attention_state
WHEN NOT EXISTS (
    SELECT 1 FROM animal_care_attention_events
    WHERE animal_id = NEW.animal_id AND farm_id = NEW.farm_id
      AND is_flagged = NEW.is_flagged AND simulation_hour = NEW.simulation_hour
      AND COALESCE(note, '') = COALESCE(NEW.note, '')
)
BEGIN
    SELECT RAISE(ABORT, 'care flag state requires an event record');
END;

CREATE TRIGGER IF NOT EXISTS trg_animal_care_attention_state_no_delete
BEFORE DELETE ON animal_care_attention_state
BEGIN
    SELECT RAISE(ABORT, 'care flag state cannot be deleted');
END;

CREATE TRIGGER IF NOT EXISTS trg_animal_care_attention_events_no_update
BEFORE UPDATE ON animal_care_attention_events
BEGIN
    SELECT RAISE(ABORT, 'care flag history is append-only');
END;

CREATE TRIGGER IF NOT EXISTS trg_animal_care_attention_events_no_delete
BEFORE DELETE ON animal_care_attention_events
BEGIN
    SELECT RAISE(ABORT, 'care flag history is append-only');
END;
