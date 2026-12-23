-- Livestock Dynasty / SQLite schema migration 0022
-- Auditable staff work linked to completed horse training sessions.
CREATE TABLE IF NOT EXISTS horse_training_staff_work (
    assignment_id TEXT NOT NULL,
    training_record_id TEXT NOT NULL UNIQUE,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    task_code TEXT NOT NULL CHECK (task_code = 'horse_training'),
    work_units REAL NOT NULL CHECK (work_units > 0),
    hours_used REAL NOT NULL CHECK (hours_used > 0),
    PRIMARY KEY (assignment_id, training_record_id),
    FOREIGN KEY (assignment_id) REFERENCES farm_staff_assignments(assignment_id) ON DELETE RESTRICT,
    FOREIGN KEY (training_record_id) REFERENCES horse_training_sessions(record_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_horse_training_staff_work_assignment_time
    ON horse_training_staff_work(assignment_id, simulation_hour);

CREATE TRIGGER IF NOT EXISTS trg_horse_training_staff_work_validate
BEFORE INSERT ON horse_training_staff_work
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1
        FROM farm_staff_assignments a
        INNER JOIN horse_training_sessions h ON h.record_id = NEW.training_record_id
        WHERE a.assignment_id = NEW.assignment_id
          AND a.farm_id = h.farm_id
          AND a.task_code = 'horse_training'
          AND (a.species_code IS NULL OR a.species_code = 'horse')
          AND a.staff_id = h.trainer_staff_id
          AND a.assigned_hour <= h.started_hour
          AND (a.ended_hour IS NULL OR a.ended_hour >= h.ended_hour)
          AND NEW.simulation_hour = h.ended_hour
          AND abs(NEW.work_units - h.duration_minutes) < 0.0000001
          AND abs(NEW.hours_used - (h.duration_minutes / 60.0)) < 0.0000001
    ) THEN RAISE(ABORT, 'horse training work must match its trainer assignment and session') END;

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
END;

CREATE TRIGGER IF NOT EXISTS trg_horse_training_staff_work_no_update
BEFORE UPDATE ON horse_training_staff_work
BEGIN
    SELECT RAISE(ABORT, 'horse training staff work is append-only');
END;

CREATE TRIGGER IF NOT EXISTS trg_horse_training_staff_work_no_delete
BEFORE DELETE ON horse_training_staff_work
BEGIN
    SELECT RAISE(ABORT, 'horse training staff work is append-only');
END;
