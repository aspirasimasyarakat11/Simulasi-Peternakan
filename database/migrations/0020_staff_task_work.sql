-- Livestock Dynasty / SQLite schema migration 0020
-- Auditable staff work tied atomically to completed feeding events.
CREATE TABLE IF NOT EXISTS farm_staff_task_work (
    assignment_id TEXT NOT NULL,
    feeding_event_id TEXT NOT NULL UNIQUE,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    task_code TEXT NOT NULL CHECK (task_code = 'feeding'),
    work_units REAL NOT NULL CHECK (work_units > 0),
    hours_used REAL NOT NULL CHECK (hours_used > 0),
    PRIMARY KEY (assignment_id, feeding_event_id),
    FOREIGN KEY (assignment_id) REFERENCES farm_staff_assignments(assignment_id) ON DELETE RESTRICT,
    FOREIGN KEY (feeding_event_id) REFERENCES animal_feed_consumption_events(feeding_event_id) ON DELETE RESTRICT
);
CREATE INDEX IF NOT EXISTS idx_staff_task_work_assignment_time
    ON farm_staff_task_work(assignment_id, simulation_hour);
CREATE TRIGGER IF NOT EXISTS trg_staff_task_work_no_update
BEFORE UPDATE ON farm_staff_task_work
BEGIN SELECT RAISE(ABORT, 'staff task work is append-only'); END;
CREATE TRIGGER IF NOT EXISTS trg_staff_task_work_no_delete
BEFORE DELETE ON farm_staff_task_work
BEGIN SELECT RAISE(ABORT, 'staff task work is append-only'); END;
