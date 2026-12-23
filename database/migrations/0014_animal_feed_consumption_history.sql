-- Livestock Dynasty / SQLite schema migration 0014
-- Durable per-animal feeding events and immutable ration-line snapshots.
CREATE TABLE IF NOT EXISTS animal_feed_consumption_events (
    feeding_event_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    animal_id TEXT NOT NULL,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    total_quantity_kg_as_fed REAL NOT NULL CHECK (total_quantity_kg_as_fed > 0 AND total_quantity_kg_as_fed < 1.0e15),
    total_cost_decimal TEXT NOT NULL,
    currency_code TEXT NOT NULL CHECK (length(trim(currency_code)) = 3),
    reference_code TEXT NOT NULL CHECK (length(trim(reference_code)) > 0),
    recorded_at_utc TEXT NOT NULL,
    UNIQUE (farm_id, reference_code),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (animal_id) REFERENCES animals(animal_id) ON DELETE RESTRICT
);
CREATE INDEX IF NOT EXISTS idx_animal_feed_events_animal_time
    ON animal_feed_consumption_events(animal_id, simulation_hour);
CREATE TABLE IF NOT EXISTS animal_feed_consumption_lines (
    feeding_event_id TEXT NOT NULL,
    line_number INTEGER NOT NULL CHECK (line_number >= 0),
    ingredient_id TEXT NOT NULL CHECK (length(trim(ingredient_id)) > 0),
    quantity_kg_as_fed REAL NOT NULL CHECK (quantity_kg_as_fed > 0),
    dry_matter_fraction REAL NOT NULL CHECK (dry_matter_fraction > 0 AND dry_matter_fraction <= 1),
    crude_protein_grams_per_kg_dm REAL NOT NULL CHECK (crude_protein_grams_per_kg_dm >= 0),
    metabolizable_metabolizable_energy_mj_per_kg_dm REAL NOT NULL CHECK (metabolizable_energy_mj_per_kg_dm >= 0),
    cost_per_kg_as_fed_decimal TEXT NOT NULL,
    PRIMARY KEY (feeding_event_id, line_number),
    FOREIGN KEY (feeding_event_id) REFERENCES animal_feed_consumption_events(feeding_event_id) ON DELETE RESTRICT
);
CREATE TRIGGER IF NOT EXISTS trg_animal_feed_event_no_update
BEFORE UPDATE ON animal_feed_consumption_events
BEGIN SELECT RAISE(ABORT, 'feeding events are immutable'); END;
CREATE TRIGGER IF NOT EXISTS trg_animal_feed_event_no_delete
BEFORE DELETE ON animal_feed_consumption_events
BEGIN SELECT RAISE(ABORT, 'feeding events are immutable'); END;
CREATE TRIGGER IF NOT EXISTS trg_animal_feed_line_no_update
BEFORE UPDATE ON animal_feed_consumption_lines
BEGIN SELECT RAISE(ABORT, 'feeding ration snapshots are immutable'); END;
CREATE TRIGGER IF NOT EXISTS trg_animal_feed_line_no_delete
BEFORE DELETE ON animal_feed_consumption_lines
BEGIN SELECT RAISE(ABORT, 'feeding ration snapshots are immutable'); END;
