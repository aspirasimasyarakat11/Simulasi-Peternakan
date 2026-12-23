-- Livestock Dynasty / SQLite schema migration 0022
-- Staff work attributable to completed horse-training sessions.
CREATE TABLE IF NOT EXISTS farm_staff_horse_training_work (
    assignment_id TEXT NOT NULL,
    training_record_id TEXT NOT NULL UNIQUE,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    task_code TEXT NOT NULL CHECK (task_code = 'horse_training'),
    staff_skill_level REAL NOT NULL CHECK (staff_skill_level BETWEEN 0 AND 100),
    efficiency_multiplier REAL NOT NULL CHECK (efficiency_multiplier BETWEEN 0.75 AND 1.25),
    base_work_units_per_hour REAL NOT NULL CHECK (base_work_units_per_hour > 0),
    work_units REAL NOT NULL CHECK (work_units > 0),
    hours_used REAL NOT NULL CHECK (hours_used > 0),
    PRIMARY KEY (assignment_id, training_record_id),
    FOREIGN KEY (assignment_id) REFERENCES farm_staff_assignments(assignment_id) ON DELETE RESTRICT,
    FOREIGN KEY (training_record_id) REFERENCES horse_training_sessions(record_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_staff_horse_training_work_assignment
    ON farm_staff_horse_training_work(assignment_id, simulation_hour);

CREATE TRIGGER IF NOT EXISTS trg_staff_horse_training_work_validate_insert
BEFORE INSERT ON farm_staff_horse_training_work
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1
        FROM farm_staff_assignments a
        JOIN horse_training_sessions t ON t.record_id = NEW.training_record_id
        JOIN farm_staff_history sh ON sh.staff_id = a.staff_id
            AND sh.simulation_hour = (
                SELECT MAX(simulation_hour) FROM farm_staff_history
                WHERE staff_id = a.staff_id AND simulation_hour <= t.ended_hour
            )
        WHERE a.assignment_id = NEW.assignment_id
          AND a.task_code = 'horse_training'
          AND (a.ended_hour IS NULL OR a.ended_hour >= t.ended_hour)
          AND (a.species_code IS NULL OR a.species_code = 'horse')
          AND a.building_instance_id IS NULL
          AND a.farm_id = t.farm_id
          AND a.staff_id = t.trainer_staff_id
          AND a.assigned_hour <= t.started_hour
          AND sh.is_active = 1
          AND sh.skill_level = NEW.staff_skill_level
          AND t.ended_hour = NEW.simulation_hour
          AND NEW.hours_used = (t.ended_hour - t.started_hour)
          AND abs(NEW.efficiency_multiplier - (0.75 + NEW.staff_skill_level / 200.0)) < 0.000001
          AND abs(NEW.work_units - NEW.hours_used * NEW.base_work_units_per_hour * NEW.efficiency_multiplier) < 0.000001
    ) THEN RAISE(ABORT, 'horse training work must match an active horse-training assignment and its trainer') END;

    SELECT CASE WHEN EXISTS (
        SELECT 1
        FROM farm_staff_horse_training_work w
        JOIN horse_training_sessions existing ON existing.record_id = w.training_record_id
        JOIN horse_training_sessions incoming ON incoming.record_id = NEW.training_record_id
        WHERE w.assignment_id = NEW.assignment_id
          AND existing.started_hour < incoming.ended_hour
          AND existing.ended_hour > incoming.started_hour
    ) THEN RAISE(ABORT, 'trainer cannot have overlapping horse-training sessions') END;

    SELECT CASE WHEN (
        COALESCE((SELECT SUM(hours_used) FROM farm_staff_horse_training_work
                  WHERE assignment_id = NEW.assignment_id AND simulation_hour <= NEW.simulation_hour), 0) + NEW.hours_used
        ) > (
            NEW.simulation_hour - (SELECT assigned_hour FROM farm_staff_assignments
                                   WHERE assignment_id = NEW.assignment_id) + 0.0000001
        ) THEN RAISE(ABORT, 'horse training work exceeds elapsed assignment capacity') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_staff_horse_training_work_immutable_update
BEFORE UPDATE ON farm_staff_horse_training_work
BEGIN
    SELECT RAISE(ABORT, 'horse training staff work is append-only');
END;

CREATE TRIGGER IF NOT EXISTS trg_staff_horse_training_work_immutable_delete
BEFORE DELETE ON farm_staff_horse_training_work
BEGIN
    SELECT RAISE(ABORT, 'horse training staff work is append-only');
END;
