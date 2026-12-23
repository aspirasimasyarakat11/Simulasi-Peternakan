-- Livestock Dynasty / SQLite schema migration 0018
-- Persist feed composition and its source alongside farm-specific cost assumptions.
CREATE TABLE IF NOT EXISTS farm_feed_ingredient_profiles (
    farm_id TEXT NOT NULL,
    ingredient_id TEXT NOT NULL CHECK (length(trim(ingredient_id)) > 0),
    dry_matter_fraction REAL NOT NULL CHECK (dry_matter_fraction > 0 AND dry_matter_fraction <= 1),
    metabolizable_energy_mj_per_kg_dm REAL NOT NULL CHECK (metabolizable_energy_mj_per_kg_dm >= 0),
    crude_protein_grams_per_kg_dm REAL NOT NULL CHECK (crude_protein_grams_per_kg_dm >= 0),
    crude_fiber_grams_per_kg_dm REAL NOT NULL CHECK (crude_fiber_grams_per_kg_dm >= 0),
    calcium_grams_per_kg_dm REAL NOT NULL CHECK (calcium_grams_per_kg_dm >= 0),
    phosphorus_grams_per_kg_dm REAL NOT NULL CHECK (phosphorus_grams_per_kg_dm >= 0),
    cost_per_kg_as_fed_decimal TEXT NOT NULL CHECK (CAST(cost_per_kg_as_fed_decimal AS REAL) >= 0),
    currency_code TEXT NOT NULL CHECK (length(currency_code) = 3),
    source_reference TEXT NOT NULL CHECK (length(trim(source_reference)) > 0),
    updated_at_utc TEXT NOT NULL,
    PRIMARY KEY (farm_id, ingredient_id),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_feed_ingredient_profiles_farm
    ON farm_feed_ingredient_profiles(farm_id, ingredient_id);
