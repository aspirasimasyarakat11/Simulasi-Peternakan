-- Append-only, provenance-linked Astra care assessments and deterministic queue positions.
-- Signals are supplied by validated domain assessments; persistence does not infer clinical meaning.
CREATE TABLE IF NOT EXISTS astra_care_assessments (
    assessment_id TEXT PRIMARY KEY,
    queue_snapshot_id TEXT NOT NULL,
    farm_id TEXT NOT NULL,
    animal_id TEXT NOT NULL,
    species_code TEXT NOT NULL CHECK (length(trim(species_code)) > 0),
    action_code TEXT NOT NULL CHECK (length(trim(action_code)) > 0),
    assessed_hour INTEGER NOT NULL CHECK (assessed_hour >= 0),
    welfare_risk REAL NOT NULL CHECK (welfare_risk BETWEEN 0 AND 1),
    time_urgency REAL NOT NULL CHECK (time_urgency BETWEEN 0 AND 1),
    evidence_confidence REAL NOT NULL CHECK (evidence_confidence BETWEEN 0 AND 1),
    assessment_reference TEXT NOT NULL CHECK (length(trim(assessment_reference)) > 0),
    queue_position INTEGER NOT NULL CHECK (queue_position > 0),
    engine_version TEXT NOT NULL CHECK (length(trim(engine_version)) > 0),
    created_at_utc TEXT NOT NULL,
    UNIQUE(queue_snapshot_id, queue_position),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (animal_id) REFERENCES animals(animal_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_astra_care_farm_queue
    ON astra_care_assessments(farm_id, queue_snapshot_id, queue_position);
CREATE INDEX IF NOT EXISTS idx_astra_care_animal_time
    ON astra_care_assessments(animal_id, assessed_hour);

CREATE TABLE IF NOT EXISTS astra_care_assessment_sources (
    assessment_id TEXT NOT NULL,
    observation_id TEXT NOT NULL,
    PRIMARY KEY (assessment_id, observation_id),
    FOREIGN KEY (assessment_id) REFERENCES astra_care_assessments(assessment_id) ON DELETE RESTRICT,
    FOREIGN KEY (observation_id) REFERENCES animal_health_observations(observation_id) ON DELETE RESTRICT
);

CREATE TRIGGER IF NOT EXISTS trg_astra_care_assessment_validate
BEFORE INSERT ON astra_care_assessments
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals a
        JOIN animal_current_ownership o ON o.animal_id = a.animal_id
        WHERE a.animal_id = NEW.animal_id
          AND a.species_code = NEW.species_code
          AND o.farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'Astra assessment animal must match species and be owned by the recording farm') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_astra_care_source_validate
BEFORE INSERT ON astra_care_assessment_sources
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM astra_care_assessments a
        JOIN animal_health_observations h
          ON h.observation_id = NEW.observation_id
         AND h.animal_id = a.animal_id
         AND h.farm_id = a.farm_id
        WHERE a.assessment_id = NEW.assessment_id
          AND h.simulation_hour <= a.assessed_hour
    ) THEN RAISE(ABORT, 'Astra source observation must belong to the same farm and animal and not be from the future') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_astra_care_assessment_no_update
BEFORE UPDATE ON astra_care_assessments
BEGIN
    SELECT RAISE(ABORT, 'Astra care assessments are append-only; append a new assessment instead');
END;
CREATE TRIGGER IF NOT EXISTS trg_astra_care_assessment_no_delete
BEFORE DELETE ON astra_care_assessments
BEGIN
    SELECT RAISE(ABORT, 'Astra care assessments are append-only');
END;
CREATE TRIGGER IF NOT EXISTS trg_astra_care_sources_no_update
BEFORE UPDATE ON astra_care_assessment_sources
BEGIN
    SELECT RAISE(ABORT, 'Astra assessment provenance is append-only');
END;
CREATE TRIGGER IF NOT EXISTS trg_astra_care_sources_no_delete
BEFORE DELETE ON astra_care_assessment_sources
BEGIN
    SELECT RAISE(ABORT, 'Astra assessment provenance is append-only');
END;
