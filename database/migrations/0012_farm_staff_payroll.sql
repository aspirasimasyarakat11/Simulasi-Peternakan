-- Livestock Dynasty / SQLite schema migration 0012
-- Farm staff roster, role/skill/wage history, and finance-linked daily payroll.
CREATE TABLE IF NOT EXISTS farm_staff_members (
    staff_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    display_name TEXT NOT NULL CHECK (length(trim(display_name)) > 0),
    role_code TEXT NOT NULL CHECK (length(trim(role_code)) > 0),
    skill_level REAL NOT NULL CHECK (skill_level BETWEEN 0 AND 100),
    daily_wage_decimal TEXT NOT NULL CHECK (CAST(daily_wage_decimal AS REAL) > 0),
    hired_hour INTEGER NOT NULL CHECK (hired_hour >= 0),
    is_active INTEGER NOT NULL CHECK (is_active IN (0,1)),
    last_paid_hour INTEGER NULL CHECK (last_paid_hour IS NULL OR last_paid_hour >= hired_hour),
    last_updated_hour INTEGER NOT NULL CHECK (last_updated_hour >= hired_hour),
    created_at_utc TEXT NOT NULL,
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_staff_farm_active
    ON farm_staff_members(farm_id, is_active, role_code);

CREATE TABLE IF NOT EXISTS farm_staff_history (
    staff_id TEXT NOT NULL,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    role_code TEXT NOT NULL,
    skill_level REAL NOT NULL CHECK (skill_level BETWEEN 0 AND 100),
    daily_wage_decimal TEXT NOT NULL CHECK (CAST(daily_wage_decimal AS REAL) > 0),
    is_active INTEGER NOT NULL CHECK (is_active IN (0,1)),
    notes TEXT NULL,
    PRIMARY KEY (staff_id, simulation_hour),
    FOREIGN KEY (staff_id) REFERENCES farm_staff_members(staff_id) ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS farm_staff_payroll (
    payroll_id TEXT PRIMARY KEY,
    staff_id TEXT NOT NULL,
    farm_id TEXT NOT NULL,
    paid_at_hour INTEGER NOT NULL CHECK (paid_at_hour >= 0 AND paid_at_hour % 24 = 0),
    amount_decimal TEXT NOT NULL CHECK (CAST(amount_decimal AS REAL) > 0),
    days_paid INTEGER NOT NULL CHECK (days_paid >= 1),
    currency_code TEXT NOT NULL CHECK (length(currency_code) = 3),
    finance_transaction_id TEXT NOT NULL,
    reference_code TEXT NOT NULL CHECK (length(trim(reference_code)) > 0),
    recorded_at_utc TEXT NOT NULL,
    UNIQUE (staff_id, paid_at_hour),
    UNIQUE (farm_id, reference_code),
    FOREIGN KEY (staff_id) REFERENCES farm_staff_members(staff_id) ON DELETE RESTRICT,
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT,
    FOREIGN KEY (farm_id, finance_transaction_id)
        REFERENCES farm_finance_transactions(farm_id, transaction_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_staff_payroll_farm_time
    ON farm_staff_payroll(farm_id, paid_at_hour);

CREATE TRIGGER IF NOT EXISTS trg_staff_initial_history
AFTER INSERT ON farm_staff_members
BEGIN
    INSERT INTO farm_staff_history
        (staff_id, simulation_hour, role_code, skill_level, daily_wage_decimal, is_active, notes)
    VALUES (NEW.staff_id, NEW.hired_hour, NEW.role_code, NEW.skill_level,
            NEW.daily_wage_decimal, NEW.is_active, 'Hired');
END;

CREATE TRIGGER IF NOT EXISTS trg_staff_validate_update
BEFORE UPDATE ON farm_staff_members
BEGIN
    SELECT CASE WHEN NEW.staff_id <> OLD.staff_id OR NEW.farm_id <> OLD.farm_id
        OR NEW.display_name <> OLD.display_name OR NEW.hired_hour <> OLD.hired_hour
        THEN RAISE(ABORT, 'staff identity and hiring facts are immutable') END;
    SELECT CASE WHEN NEW.last_updated_hour < OLD.last_updated_hour
        THEN RAISE(ABORT, 'staff changes must be chronological') END;
    SELECT CASE WHEN (NEW.role_code <> OLD.role_code OR NEW.skill_level <> OLD.skill_level
        OR NEW.daily_wage_decimal <> OLD.daily_wage_decimal OR NEW.is_active <> OLD.is_active)
        AND NEW.last_updated_hour <= OLD.last_updated_hour
        THEN RAISE(ABORT, 'staff contract changes require a later effective hour') END;
    SELECT CASE WHEN OLD.last_paid_hour IS NOT NULL
        AND (NEW.role_code <> OLD.role_code OR NEW.skill_level <> OLD.skill_level
             OR NEW.daily_wage_decimal <> OLD.daily_wage_decimal OR NEW.is_active <> OLD.is_active)
        AND NEW.last_updated_hour <= OLD.last_paid_hour
        THEN RAISE(ABORT, 'staff contract changes cannot be backdated before an issued payroll') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_staff_change_history
AFTER UPDATE ON farm_staff_members
WHEN NEW.role_code <> OLD.role_code OR NEW.skill_level <> OLD.skill_level
  OR NEW.daily_wage_decimal <> OLD.daily_wage_decimal OR NEW.is_active <> OLD.is_active
BEGIN
    INSERT INTO farm_staff_history
        (staff_id, simulation_hour, role_code, skill_level, daily_wage_decimal, is_active, notes)
    VALUES (NEW.staff_id, NEW.last_updated_hour, NEW.role_code, NEW.skill_level,
            NEW.daily_wage_decimal, NEW.is_active, 'Staff contract updated');
END;

CREATE TRIGGER IF NOT EXISTS trg_staff_payroll_validate
BEFORE INSERT ON farm_staff_payroll
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM farm_staff_members
        WHERE staff_id = NEW.staff_id AND farm_id = NEW.farm_id AND is_active = 1
          AND hired_hour <= NEW.paid_at_hour
          AND (last_paid_hour IS NULL OR last_paid_hour < NEW.paid_at_hour)
    ) THEN RAISE(ABORT, 'staff member is not eligible for this payroll period') END;
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM farm_finance_transactions
        WHERE farm_id = NEW.farm_id AND transaction_id = NEW.finance_transaction_id
          AND transaction_type = 7 AND amount_decimal = NEW.amount_decimal
          AND currency_code = NEW.currency_code AND simulation_hour = NEW.paid_at_hour
          AND reference_code = NEW.reference_code
    ) THEN RAISE(ABORT, 'staff payroll must match its farm finance transaction') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_staff_payroll_mark_paid
AFTER INSERT ON farm_staff_payroll
BEGIN
    UPDATE farm_staff_members SET last_paid_hour = NEW.paid_at_hour
    WHERE staff_id = NEW.staff_id;
END;

CREATE TRIGGER IF NOT EXISTS trg_staff_history_no_update
BEFORE UPDATE ON farm_staff_history
BEGIN
    SELECT RAISE(ABORT, 'staff contract history is append-only');
END;
CREATE TRIGGER IF NOT EXISTS trg_staff_history_no_delete
BEFORE DELETE ON farm_staff_history
BEGIN
    SELECT RAISE(ABORT, 'staff contract history is append-only');
END;
CREATE TRIGGER IF NOT EXISTS trg_staff_payroll_no_update
BEFORE UPDATE ON farm_staff_payroll
BEGIN
    SELECT RAISE(ABORT, 'staff payroll history is append-only');
END;
CREATE TRIGGER IF NOT EXISTS trg_staff_payroll_no_delete
BEFORE DELETE ON farm_staff_payroll
BEGIN
    SELECT RAISE(ABORT, 'staff payroll history is append-only');
END;

CREATE TRIGGER IF NOT EXISTS trg_staff_no_delete
BEFORE DELETE ON farm_staff_members
BEGIN
    SELECT RAISE(ABORT, 'staff records are retained for payroll audit');
END;
