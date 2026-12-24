-- Livestock Dynasty / SQLite schema migration 0035
-- Treatment ownership follows current ownership after an animal is transferred.
DROP TRIGGER IF EXISTS trg_animal_treatment_belongs_to_farm;
CREATE TRIGGER trg_animal_treatment_belongs_to_farm
BEFORE INSERT ON animal_treatment_events
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animal_current_ownership
        WHERE animal_id = NEW.animal_id AND farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'treatment animal must belong to the recording farm') END;
END;
