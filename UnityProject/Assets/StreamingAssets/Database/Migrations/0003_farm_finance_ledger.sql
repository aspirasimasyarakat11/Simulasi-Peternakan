-- Livestock Dynasty / SQLite schema migration 0003
-- Append-only farm cash transactions with an auditable per-farm sequence.
CREATE TABLE IF NOT EXISTS farm_finance_transactions (
    farm_id TEXT NOT NULL,
    entry_sequence INTEGER NOT NULL CHECK (entry_sequence >= 1),
    transaction_id TEXT NOT NULL,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    transaction_type INTEGER NOT NULL CHECK (transaction_type BETWEEN 0 AND 16),
    amount_decimal TEXT NOT NULL CHECK (CAST(amount_decimal AS REAL) > 0),
    currency_code TEXT NOT NULL CHECK (length(currency_code) = 3),
    description TEXT NOT NULL CHECK (length(trim(description)) > 0),
    reference_code TEXT NULL,
    balance_after_decimal TEXT NOT NULL CHECK (CAST(balance_after_decimal AS REAL) >= 0),
    PRIMARY KEY (farm_id, entry_sequence),
    UNIQUE (farm_id, transaction_id),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_farm_finance_reference
    ON farm_finance_transactions(farm_id, reference_code)
    WHERE reference_code IS NOT NULL AND length(trim(reference_code)) > 0;

CREATE UNIQUE INDEX IF NOT EXISTS ux_farm_finance_opening_balance
    ON farm_finance_transactions(farm_id)
    WHERE transaction_type = 0;

CREATE INDEX IF NOT EXISTS idx_farm_finance_hour
    ON farm_finance_transactions(farm_id, simulation_hour, entry_sequence);
