-- Livestock Dynasty / SQLite schema migration 0023
-- Preserve the trainer skill and work-rate inputs used for horse-training staff work.
ALTER TABLE horse_training_staff_work
    ADD COLUMN staff_skill_level REAL NULL
    CHECK (staff_skill_level IS NULL OR staff_skill_level BETWEEN 0 AND 100);

ALTER TABLE horse_training_staff_work
    ADD COLUMN efficiency_multiplier REAL NULL
    CHECK (efficiency_multiplier IS NULL OR efficiency_multiplier BETWEEN 0.75 AND 1.25);

ALTER TABLE horse_training_staff_work
    ADD COLUMN base_work_units_per_hour REAL NULL
    CHECK (base_work_units_per_hour IS NULL OR base_work_units_per_hour > 0);

DROP TRIGGER IF EXISTS trg_horse_training_staff_work_validate;

CREATE TRIGGER trg_horse_training_staff_work_validate
BEFORE INSERT ON horse_training_staff_work
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1
        FROM farm_staff_assignments a
        INNER JOIN horse_training_sessions h ON h.record_id = NEW.training_record_id
        INNER JOIN farm_staff_history sh ON sh.staff_id = a.staff_id
            AND sh.simulation_hour = (
                SELECT MAX(simulation_hour) FROM farm_staff_history
                WHERE staff_id = a.staff_id AND simulation_hour <= h.ended_hour
            )
        WHERE a.assignment_id = NEW.assignment_id
          AND a.farm_id = h.farm_id
          AND a.task_code = 'horse_training'
          AND (a.species_code IS NULL OR a.species_code = 'horse')
          AND a.building_instance_id IS NULL
          AND a.staff_id = h.trainer_staff_id
          AND a.assigned_hour <= h.started_hour
          AND (a.ended_hour IS NULL OR a.ended_hour >= h.ended_hour)
          AND sh.is_active = 1
          AND sh.skill_level = NEW.staff_skill_level
          AND NEW.simulation_hour = h.ended_hour
          AND abs(NEW.hours_used - (h.ended_hour - h.started_hour)) < 0.0000001
          AND NEW.staff_skill_level IS NOT NULL
          AND NEW.efficiency_multiplier IS NOT NULL
          AND NEW.base_work_units_per_hour IS NOT NULL
          AND abs(NEW.efficiency_multiplier - (0.75 + NEW.staff_skill_level / 200.0)) < 0.000001
          AND abs(NEW.work_units - NEW.hours_used * NEW.base_work_units_per_hour * NEW.efficiency_multiplier) < 0.000001
    ) THEN RAISE(ABORT, 'horse training staff work must match historical trainer skill, assignment, and session') END;

    SELECT CASE WHEN EXISTS (
        SELECT 1
        FROM horse_training_staff_work existing_work
        INNER JOIN horse_training_sessions existing_session
            ON existing_session.record_id = existing_work.training_record_id
        INNER JOIN horse_training_sessions new_session
            ON new_session.record_id = NEW.training_record_id
        WHERE existing_work.assignment_id = NEW.assignment_id
          AND existing_session.started_hour < new_session.ended_hour
          AND existing_session.ended_hour > new_session.started_hour
    ) THEN RAISE(ABORT, 'one trainer cannot conduct overlapping horse training sessions') END;

    SELECT CASE WHEN (
        COALESCE((SELECT SUM(hours_used) FROM horse_training_staff_work
                  WHERE assignment_id = NEW.assignment_id
                    AND simulation_hour <= NEW.simulation_hour), 0) + NEW.hours_used
        ) > (
            NEW.simulation_hour - (SELECT assigned_hour FROM farm_staff_assignments
                                   WHERE assignment_id = NEW.assignment_id) + 0.0000001
        ) THEN RAISE(ABORT, 'horse training work exceeds elapsed assignment capacity') END;
END;
