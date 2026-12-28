-- Livestock Dynasty / SQLite schema migration 0039
-- Append-only completion history for resource-care staff work.
-- Work units and hours are operational observations supplied by gameplay;
-- this schema does not encode biological demand or treatment recommendations.
CREATE TABLE IF NOT EXISTS animal_care_resource_staff_work (
    work_event_id TEXT PRIMARY KEY,
    assignment_id TEXT NOT NULL,
    farm_id TEXT NOT NULL,
    species_code TEXT NOT NULL,
    reason_code TEXT NOT NULL CHECK (reason_code IN ('clean_water_shortfall', 'temperature_outside_reference', 'humidity_outside_reference')),
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    affected_animal_count INTEGER NOT NULL CHECK (affected_animal_count > 0),
    completed_work_units REAL NOT NULL CHECK (completed_work_units > 0),
    hours_used REAL NOT NULL CHECK (hours_used > 0),
    notes TEXT NULL,
    recorded_at_utc TEXT NOT NULL,
    FOREIGN KEY (assignment_id) REFERENCES farm_staff_assignments(assignment_id) ON DELETE RESTRICT,
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (species_code) REFERENCES species(species_code) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_animal_care_resource_staff_work_farm_time
    ON animal_care_resource_staff_work(farm_id, simulation_hour);
CREATE INDEX IF NOT EXISTS idx_animal_care_resource_staff_work_assignment_time
    ON animal_care_resource_staff_work(assignment_id, simulation_hour);

CREATE TRIGGER IF NOT EXISTS trg_animal_care_resource_staff_work_validate
BEFORE INSERT ON animal_care_resource_staff_work
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1
        FROM farm_staff_assignments a
        INNER JOIN farm_staff_members s ON s.staff_id = a.staff_id
        WHERE a.assignment_id = NEW.assignment_id
          AND a.farm_id = NEW.farm_id
          AND a.task_code = 'animal_care'
          AND (a.species_code IS NULL OR a.species_code = NEW.species_code)
          AND a.assigned_hour <= NEW.simulation_hour
          AND (a.ended_hour IS NULL OR a.ended_hour >= NEW.simulation_hour)
          AND s.farm_id = NEW.farm_id
          AND s.is_active = 1
    ) THEN RAISE(ABORT, 'resource-care work must match an active farm animal-care assignment') END;

    SELECT CASE WHEN (
        SELECT COALESCE(SUM(hours_used), 0)
        FROM animal_care_resource_staff_work
        WHERE assignment_id = NEW.assignment_id
    ) + NEW.hours_used > (
        SELECT NEW.simulation_hour - assigned_hour
        FROM farm_staff_assignments
        WHERE assignment_id = NEW.assignment_id
    ) + 0.0000001
    THEN RAISE(ABORT, 'resource-care work exceeds elapsed assignment capacity') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_animal_care_resource_staff_work_no_update
BEFORE UPDATE ON animal_care_resource_staff_work
BEGIN
    SELECT RAISE(ABORT, 'resource-care staff work is append-only');
END;

CREATE TRIGGER IF NOT EXISTS trg_animal_care_resource_staff_work_no_delete
BEFORE DELETE ON animal_care_resource_staff_work
BEGIN
    SELECT RAISE(ABORT, 'resource-care staff work is append-only');
END;
