-- Livestock Dynasty / SQLite schema migration 0017
-- Preserve unknown animal birth dates without inventing age or growth baselines.
ALTER TABLE animals
    ADD COLUMN birth_time_known INTEGER NOT NULL DEFAULT 1
    CHECK (birth_time_known IN (0, 1));
