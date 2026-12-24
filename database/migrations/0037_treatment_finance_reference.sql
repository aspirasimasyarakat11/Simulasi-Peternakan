-- Livestock Dynasty / SQLite schema migration 0037
-- Preserve the exact finance reference for each settled animal treatment.
ALTER TABLE animal_treatment_events ADD COLUMN finance_reference_code TEXT NULL;
CREATE UNIQUE INDEX IF NOT EXISTS ux_animal_treatment_finance_reference
    ON animal_treatment_events(farm_id, finance_reference_code)
    WHERE finance_reference_code IS NOT NULL AND length(trim(finance_reference_code)) > 0;
