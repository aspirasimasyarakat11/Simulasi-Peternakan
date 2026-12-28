-- Livestock Dynasty / SQLite schema migration 0038
-- Training belongs to the farm that currently owns the horse, while the
-- immutable session row preserves the farm attribution at training time.
DROP TRIGGER IF EXISTS trg_horse_training_validate_insert;

CREATE TRIGGER trg_horse_training_validate_insert
BEFORE INSERT ON horse_training_sessions
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1
        FROM animals a
        INNER JOIN animal_current_ownership o ON o.animal_id = a.animal_id
        WHERE a.animal_id = NEW.horse_id
          AND a.species_code = 'horse'
          AND o.farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'training horse must be a horse owned by the selected farm') END;

    SELECT CASE WHEN NEW.trainer_staff_id IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM farm_staff_members
        WHERE staff_id = NEW.trainer_staff_id AND farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'training trainer must belong to the selected farm') END;
END;

-- Recovery measurements must inherit the farm recorded on their session.
DROP TRIGGER IF EXISTS trg_horse_training_recovery_validate_insert;

CREATE TRIGGER trg_horse_training_recovery_validate_insert
BEFORE INSERT ON horse_training_recovery_observations
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1
        FROM horse_training_sessions s
        WHERE s.record_id = NEW.training_record_id
          AND s.horse_id = NEW.horse_id
          AND s.farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'recovery observation must match its training session farm and horse') END;
END;
