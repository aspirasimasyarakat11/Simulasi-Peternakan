-- Livestock Dynasty / SQLite schema migration 0040
-- Persist evidence-scoped nutrient requirement profiles; no biological defaults are seeded.
CREATE TABLE IF NOT EXISTS species_nutrient_requirement_profiles (
    profile_id TEXT PRIMARY KEY CHECK (length(trim(profile_id)) > 0),
    species_code TEXT NOT NULL,
    breed_scope TEXT NOT NULL CHECK (length(trim(breed_scope)) > 0),
    animal_class TEXT NOT NULL CHECK (length(trim(animal_class)) > 0),
    production_stage TEXT NOT NULL CHECK (length(trim(production_stage)) > 0),
    minimum_dry_matter_kg REAL NOT NULL CHECK (minimum_dry_matter_kg >= 0),
    maximum_dry_matter_kg REAL NOT NULL CHECK (maximum_dry_matter_kg >= minimum_dry_matter_kg),
    minimum_energy_mj REAL NOT NULL CHECK (minimum_energy_mj >= 0),
    minimum_crude_protein_grams REAL NOT NULL CHECK (minimum_crude_protein_grams >= 0),
    minimum_crude_fiber_grams REAL NOT NULL CHECK (minimum_crude_fiber_grams >= 0),
    minimum_calcium_grams REAL NOT NULL CHECK (minimum_calcium_grams >= 0),
    minimum_phosphorus_grams REAL NOT NULL CHECK (minimum_phosphorus_grams >= 0),
    source_title TEXT NOT NULL CHECK (length(trim(source_title)) > 0),
    source_uri TEXT NOT NULL CHECK (length(trim(source_uri)) > 0),
    source_publisher TEXT NOT NULL CHECK (length(trim(source_publisher)) > 0),
    population_scope TEXT NOT NULL CHECK (length(trim(population_scope)) > 0),
    evidence_grade INTEGER NOT NULL CHECK (evidence_grade BETWEEN 0 AND 5),
    review_status TEXT NOT NULL CHECK (review_status IN ('draft','research','approved','rejected')),
    created_at_utc TEXT NOT NULL,
    FOREIGN KEY (species_code) REFERENCES species(species_code),
    UNIQUE (species_code, breed_scope, animal_class, production_stage)
);
CREATE INDEX IF NOT EXISTS idx_species_nutrient_profile_lookup
    ON species_nutrient_requirement_profiles(species_code, breed_scope, animal_class, production_stage, review_status);
