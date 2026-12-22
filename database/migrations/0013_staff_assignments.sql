-- Livestock Dynasty / SQLite schema migration 0013
-- Staff assignments to species/tasks/buildings with immutable assignment history.
CREATE TABLE IF NOT EXISTS farm_staff_assignments (
    assignment_id TEXT PRIMARY KEY,
    staff_id TEXT NOT NULL,
    farm_id TEXT NOT NULL,
    building_instance_id TEXT NULL,
    species_code TEXT NULL,
    task_code TEXT NOT NULL CHECK (task_code IN (
        'management', 'animal_care', 'feeding', 'feed_preparation', 'cleaning',
        'milking', 'egg_collection', 'breeding', 'veterinary',
        'horse_training', 'racing_support', 'building_maintenance', 'equipment_operation'
    )),
    assigned_hour INTEGER NOT NULL CHECK (assigned_hour >= 0),
    ended_hour INTEGER NULL CHECK (ended_hour IS NULL OR ended_hour >= assigned_hour),
    last_updated_hour INTEGER NOT NULL CHECK (last_updated_hour >= assigned_hour),
    FOREIGN KEY (staff_id) REFERENCES farm_staff_members(staff_id) ON DELETE RESTRICT,
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (building_instance_id) REFERENCES farm_building_instances(instance_id) ON DELETE RESTRICT,
    FOREIGN KEY (species_code) REFERENCES species(species_code) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_staff_one_active_assignment
    ON farm_staff_assignments(staff_id) WHERE ended_hour IS NULL;
CREATE INDEX IF NOT EXISTS idx_staff_assignments_farm_task
    ON farm_staff_assignments(farm_id, task_code, assigned_hour);

CREATE TABLE IF NOT EXISTS farm_staff_assignment_history (
    assignment_id TEXT NOT NULL,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    event_type INTEGER NOT NULL CHECK (event_type IN (0,1)),
    notes TEXT NULL,
    PRIMARY KEY (assignment_id, simulation_hour),
    FOREIGN KEY (assignment_id) REFERENCES farm_staff_assignments(assignment_id) ON DELETE RESTRICT
);

CREATE TRIGGER IF NOT EXISTS trg_staff_assignment_validate
BEFORE INSERT ON farm_staff_assignments
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM farm_staff_members
        WHERE staff_id = NEW.staff_id AND farm_id = NEW.farm_id
          AND is_active = 1 AND hired_hour <= NEW.assigned_hour
          AND last_updated_hour <= NEW.assigned_hour
    ) THEN RAISE(ABORT, 'only active staff of the farm can be assigned') END;
    SELECT CASE WHEN NEW.species_code IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM species WHERE species_code = NEW.species_code AND is_playable = 1
    ) THEN RAISE(ABORT, 'staff assignments must target a playable species') END;
    SELECT CASE WHEN NEW.building_instance_id IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM farm_building_instances
        WHERE instance_id = NEW.building_instance_id AND farm_id = NEW.farm_id
          AND is_operational = 1
    ) THEN RAISE(ABORT, 'staff can only be assigned to an operational building on their farm') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_staff_assignment_initial_history
AFTER INSERT ON farm_staff_assignments
BEGIN
    INSERT INTO farm_staff_assignment_history
        (assignment_id, simulation_hour, event_type, notes)
    VALUES (NEW.assignment_id, NEW.assigned_hour, 0, 'Staff assigned to task');
END;

CREATE TRIGGER IF NOT EXISTS trg_staff_assignment_validate_update
BEFORE UPDATE ON farm_staff_assignments
BEGIN
    SELECT CASE WHEN NEW.assignment_id <> OLD.assignment_id OR NEW.staff_id <> OLD.staff_id
        OR NEW.farm_id <> OLD.farm_id OR NEW.building_instance_id IS NOT OLD.building_instance_id
        OR NEW.species_code IS NOT OLD.species_code OR NEW.task_code <> OLD.task_code
        OR NEW.assigned_hour <> OLD.assigned_hour
        THEN RAISE(ABORT, 'staff assignment facts are immutable') END;
    SELECT CASE WHEN OLD.ended_hour IS NOT NULL OR NEW.ended_hour IS NULL
        THEN RAISE(ABORT, 'staff assignment can only be ended once') END;
    SELECT CASE WHEN NEW.ended_hour <= OLD.assigned_hour
        OR NEW.last_updated_hour < OLD.last_updated_hour
        OR NEW.last_updated_hour <> NEW.ended_hour
        THEN RAISE(ABORT, 'staff assignment end time must be chronological') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_staff_assignment_end_history
AFTER UPDATE ON farm_staff_assignments
WHEN NEW.ended_hour IS NOT NULL AND OLD.ended_hour IS NULL
BEGIN
    INSERT INTO farm_staff_assignment_history
        (assignment_id, simulation_hour, event_type, notes)
    VALUES (NEW.assignment_id, NEW.ended_hour, 1, 'Staff assignment ended');
END;

CREATE TRIGGER IF NOT EXISTS trg_staff_assignment_history_no_update
BEFORE UPDATE ON farm_staff_assignment_history
BEGIN
    SELECT RAISE(ABORT, 'staff assignment history is append-only');
END;
CREATE TRIGGER IF NOT EXISTS trg_staff_assignment_history_no_delete
BEFORE DELETE ON farm_staff_assignment_history
BEGIN
    SELECT RAISE(ABORT, 'staff assignment history is append-only');
END;

CREATE TRIGGER IF NOT EXISTS trg_staff_cannot_leave_with_active_assignment
BEFORE UPDATE OF is_active ON farm_staff_members
WHEN OLD.is_active = 1 AND NEW.is_active = 0
 AND EXISTS (SELECT 1 FROM farm_staff_assignments
             WHERE staff_id = OLD.staff_id AND ended_hour IS NULL)
BEGIN
    SELECT RAISE(ABORT, 'end active staff assignments before terminating staff');
END;
