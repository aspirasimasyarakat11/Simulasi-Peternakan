-- Durable mammalian gestation cycles. Avian egg incubation remains in avian_eggs.
CREATE TABLE IF NOT EXISTS mammalian_reproductive_cycles (
    cycle_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    dam_id TEXT NOT NULL,
    sire_id TEXT NOT NULL,
    species_code TEXT NOT NULL,
    cycle_type INTEGER NOT NULL CHECK (cycle_type = 1),
    started_hour INTEGER NOT NULL CHECK (started_hour >= 0),
    due_hour INTEGER NOT NULL CHECK (due_hour > started_hour),
    expected_offspring_min INTEGER NOT NULL CHECK (expected_offspring_min >= 1),
    expected_offspring_max INTEGER NOT NULL CHECK (expected_offspring_max >= expected_offspring_min),
    recovery_hours INTEGER NOT NULL CHECK (recovery_hours >= 0),
    status INTEGER NOT NULL DEFAULT 1 CHECK (status IN (1, 2, 3)),
    outcome_reason TEXT NULL,
    ended_hour INTEGER NULL CHECK (ended_hour IS NULL OR ended_hour >= started_hour),
    next_eligible_hour INTEGER NULL,
    created_at_utc TEXT NOT NULL,
    CHECK (dam_id <> sire_id),
    CHECK (species_code NOT IN ('chicken', 'duck')),
    CHECK (
        (status = 1 AND outcome_reason IS NULL AND ended_hour IS NULL AND next_eligible_hour IS NULL)
        OR
        (status = 2 AND outcome_reason LIKE 'completed:%' AND ended_hour IS NOT NULL
            AND next_eligible_hour IS NOT NULL AND next_eligible_hour >= ended_hour)
        OR
        (status = 3 AND outcome_reason IS NOT NULL AND length(trim(outcome_reason)) > 0
            AND ended_hour IS NOT NULL AND next_eligible_hour IS NULL)
    ),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id),
    FOREIGN KEY (dam_id, species_code) REFERENCES animals(animal_id, species_code),
    FOREIGN KEY (sire_id, species_code) REFERENCES animals(animal_id, species_code)
);

CREATE UNIQUE INDEX IF NOT EXISTS idx_mammalian_reproductive_active_dam
    ON mammalian_reproductive_cycles(dam_id) WHERE status = 1;
CREATE INDEX IF NOT EXISTS idx_mammalian_reproductive_farm_due
    ON mammalian_reproductive_cycles(farm_id, status, due_hour);
CREATE INDEX IF NOT EXISTS idx_mammalian_reproductive_sire
    ON mammalian_reproductive_cycles(sire_id, started_hour);

CREATE TRIGGER IF NOT EXISTS trg_mammalian_cycle_dam_eligibility
BEFORE INSERT ON mammalian_reproductive_cycles
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals
        WHERE animal_id = NEW.dam_id AND species_code = NEW.species_code
          AND sex = 1 AND lifecycle_status = 0 AND birth_time_known = 1 AND birth_hour <= NEW.started_hour
    ) THEN RAISE(ABORT, 'gestation dam must be an alive female of the same species and born before cycle start') END;
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals
        WHERE animal_id = NEW.sire_id AND species_code = NEW.species_code
          AND sex = 2 AND lifecycle_status = 0 AND birth_time_known = 1 AND birth_hour <= NEW.started_hour
    ) THEN RAISE(ABORT, 'gestation sire must be an alive male of the same species and born before cycle start') END;
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animal_current_ownership
        WHERE animal_id = NEW.dam_id AND farm_id = NEW.farm_id
    ) OR NOT EXISTS (
        SELECT 1 FROM animal_current_ownership
        WHERE animal_id = NEW.sire_id AND farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'both gestation parents must be currently owned by the recording farm') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_mammalian_cycle_identity_immutable
BEFORE UPDATE OF cycle_id, farm_id, dam_id, sire_id, species_code, cycle_type,
    started_hour, due_hour, expected_offspring_min, expected_offspring_max,
    recovery_hours, created_at_utc
ON mammalian_reproductive_cycles
BEGIN
    SELECT RAISE(ABORT, 'mammalian reproductive cycle identity and schedule are immutable');
END;

CREATE TRIGGER IF NOT EXISTS trg_mammalian_cycle_terminal_transition
BEFORE UPDATE OF status ON mammalian_reproductive_cycles
WHEN OLD.status <> 1 OR NEW.status NOT IN (2, 3)
BEGIN
    SELECT RAISE(ABORT, 'only an in-progress gestation can transition to completed or aborted');
END;

CREATE TRIGGER IF NOT EXISTS trg_mammalian_cycle_terminal_details_immutable
BEFORE UPDATE OF outcome_reason, ended_hour, next_eligible_hour
ON mammalian_reproductive_cycles
WHEN OLD.status <> 1
BEGIN
    SELECT RAISE(ABORT, 'terminal mammalian reproductive cycle details are immutable');
END;

CREATE TRIGGER IF NOT EXISTS trg_mammalian_cycle_no_delete
BEFORE DELETE ON mammalian_reproductive_cycles
BEGIN
    SELECT RAISE(ABORT, 'mammalian reproductive cycle history is append-only');
END;
