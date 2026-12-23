-- Livestock Dynasty / SQLite schema migration 0015
-- Immutable measured refusal/spillage and apparent feed-disappearance records.
CREATE TABLE IF NOT EXISTS animal_feed_disappearance_events (
    disappearance_event_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    animal_id TEXT NOT NULL,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    total_offered_kg_as_fed REAL NOT NULL CHECK (total_offered_kg_as_fed > 0),
    total_refused_kg_as_fed REAL NOT NULL CHECK (total_refused_kg_as_fed >= 0),
    total_spilled_kg_as_fed REAL NOT NULL CHECK (total_spilled_kg_as_fed >= 0),
    total_apparent_disappearance_kg_as_fed REAL NOT NULL CHECK (total_apparent_disappearance_kg_as_fed >= 0),
    total_apparent_dry_matter_disappearance_kg REAL NOT NULL CHECK (total_apparent_dry_matter_disappearance_kg >= 0),
    total_crude_protein_disappeared_grams REAL NOT NULL CHECK (total_crude_protein_disappeared_grams >= 0),
    total_metabolizable_energy_disappeared_mj REAL NOT NULL CHECK (total_metabolizable_energy_disappeared_mj >= 0),
    all_losses_measured INTEGER NOT NULL CHECK (all_losses_measured IN (0, 1)),
    reference_code TEXT NOT NULL CHECK (length(trim(reference_code)) > 0),
    recorded_at_utc TEXT NOT NULL,
    UNIQUE (farm_id, reference_code),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (animal_id) REFERENCES animals(animal_id) ON DELETE RESTRICT
);
CREATE INDEX IF NOT EXISTS idx_feed_disappearance_animal_time
    ON animal_feed_disappearance_events(animal_id, simulation_hour);
CREATE TABLE IF NOT EXISTS animal_feed_disappearance_lines (
    disappearance_event_id TEXT NOT NULL,
    line_number INTEGER NOT NULL CHECK (line_number >= 0),
    ingredient_id TEXT NOT NULL CHECK (length(trim(ingredient_id)) > 0),
    offered_kg_as_fed REAL NOT NULL CHECK (offered_kg_as_fed >= 0),
    refused_kg_as_fed REAL NOT NULL CHECK (refused_kg_as_fed >= 0),
    spilled_kg_as_fed REAL NOT NULL CHECK (spilled_kg_as_fed >= 0),
    apparent_disappearance_kg_as_fed REAL NOT NULL CHECK (apparent_disappearance_kg_as_fed >= 0),
    apparent_dry_matter_disappearance_kg REAL NOT NULL CHECK (apparent_dry_matter_disappearance_kg >= 0),
    crude_protein_disappeared_grams REAL NOT NULL CHECK (crude_protein_disappeared_grams >= 0),
    metabolizable_energy_disappeared_mj REAL NOT NULL CHECK (metabolizable_energy_disappeared_mj >= 0),
    all_losses_measured INTEGER NOT NULL CHECK (all_losses_measured IN (0, 1)),
    PRIMARY KEY (disappearance_event_id, line_number),
    FOREIGN KEY (disappearance_event_id) REFERENCES animal_feed_disappearance_events(disappearance_event_id) ON DELETE RESTRICT
);
CREATE TRIGGER IF NOT EXISTS trg_feed_disappearance_event_no_update
BEFORE UPDATE ON animal_feed_disappearance_events
BEGIN SELECT RAISE(ABORT, 'feed disappearance events are immutable'); END;
CREATE TRIGGER IF NOT EXISTS trg_feed_disappearance_event_no_delete
BEFORE DELETE ON animal_feed_disappearance_events
BEGIN SELECT RAISE(ABORT, 'feed disappearance events are immutable'); END;
CREATE TRIGGER IF NOT EXISTS trg_feed_disappearance_line_no_update
BEFORE UPDATE ON animal_feed_disappearance_lines
BEGIN SELECT RAISE(ABORT, 'feed disappearance lines are immutable'); END;
CREATE TRIGGER IF NOT EXISTS trg_feed_disappearance_line_no_delete
BEFORE DELETE ON animal_feed_disappearance_lines
BEGIN SELECT RAISE(ABORT, 'feed disappearance lines are immutable'); END;
