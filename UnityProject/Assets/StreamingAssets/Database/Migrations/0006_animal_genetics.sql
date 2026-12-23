-- Livestock Dynasty / SQLite schema migration 0006
-- Immutable inherited diploid genotype and timestamped genetic evaluations.
CREATE TABLE IF NOT EXISTS animal_genotype_loci (
    animal_id TEXT NOT NULL,
    species_code TEXT NOT NULL,
    locus_id TEXT NOT NULL CHECK (length(trim(locus_id)) > 0),
    maternal_allele TEXT NOT NULL CHECK (length(trim(maternal_allele)) > 0),
    paternal_allele TEXT NOT NULL CHECK (length(trim(paternal_allele)) > 0),
    recorded_at_utc TEXT NOT NULL,
    PRIMARY KEY (animal_id, locus_id),
    FOREIGN KEY (animal_id, species_code)
        REFERENCES animals(animal_id, species_code) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_genotype_species_locus
    ON animal_genotype_loci(species_code, locus_id);

CREATE TRIGGER IF NOT EXISTS trg_genotype_no_update
BEFORE UPDATE ON animal_genotype_loci
BEGIN
    SELECT RAISE(ABORT, 'inherited genotype loci are immutable');
END;
CREATE TRIGGER IF NOT EXISTS trg_genotype_no_delete
BEFORE DELETE ON animal_genotype_loci
BEGIN
    SELECT RAISE(ABORT, 'inherited genotype loci are immutable');
END;

CREATE TABLE IF NOT EXISTS animal_genetic_evaluations (
    animal_id TEXT NOT NULL,
    species_code TEXT NOT NULL,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    trait_id TEXT NOT NULL CHECK (length(trim(trait_id)) > 0),
    trait_value REAL NOT NULL CHECK (trait_value BETWEEN -1000000000000 AND 1000000000000),
    recorded_at_utc TEXT NOT NULL,
    PRIMARY KEY (animal_id, simulation_hour, trait_id),
    FOREIGN KEY (animal_id, species_code)
        REFERENCES animals(animal_id, species_code) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_genetic_evaluation_animal_time
    ON animal_genetic_evaluations(animal_id, simulation_hour);

CREATE TRIGGER IF NOT EXISTS trg_genetic_evaluation_no_update
BEFORE UPDATE ON animal_genetic_evaluations
BEGIN
    SELECT RAISE(ABORT, 'genetic evaluations are append-only');
END;
CREATE TRIGGER IF NOT EXISTS trg_genetic_evaluation_no_delete
BEFORE DELETE ON animal_genetic_evaluations
BEGIN
    SELECT RAISE(ABORT, 'genetic evaluations are append-only');
END;
