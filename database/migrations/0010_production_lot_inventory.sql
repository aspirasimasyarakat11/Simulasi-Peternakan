-- Livestock Dynasty / SQLite schema migration 0010
-- Traceable production lot inventory and immutable sales linked to farm cash entries.
CREATE TABLE IF NOT EXISTS farm_production_lots (
    farm_id TEXT NOT NULL,
    lot_id TEXT NOT NULL CHECK (length(trim(lot_id)) > 0),
    output_type INTEGER NOT NULL CHECK (output_type BETWEEN 0 AND 6),
    unit_code TEXT NOT NULL CHECK (length(trim(unit_code)) > 0),
    quantity_produced REAL NOT NULL CHECK (quantity_produced > 0),
    quantity_available REAL NOT NULL CHECK (quantity_available >= 0 AND quantity_available <= quantity_produced),
    quality_weighted_total REAL NOT NULL CHECK (quality_weighted_total >= 0),
    first_recorded_hour INTEGER NOT NULL CHECK (first_recorded_hour >= 0),
    last_recorded_hour INTEGER NOT NULL CHECK (last_recorded_hour >= first_recorded_hour),
    PRIMARY KEY (farm_id, lot_id),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_production_lots_farm_output
    ON farm_production_lots(farm_id, output_type, unit_code);

-- Backfill traceable lots recorded before this migration.
INSERT INTO farm_production_lots
    (farm_id, lot_id, output_type, unit_code, quantity_produced, quantity_available,
     quality_weighted_total, first_recorded_hour, last_recorded_hour)
SELECT farm_id, lot_id, output_type, unit_code, SUM(quantity), SUM(quantity),
       SUM(quantity * quality_score), MIN(simulation_hour), MAX(simulation_hour)
FROM animal_production_records
WHERE lot_id IS NOT NULL AND length(trim(lot_id)) > 0
GROUP BY farm_id, lot_id, output_type, unit_code;

CREATE TRIGGER IF NOT EXISTS trg_production_lot_type_consistency
BEFORE INSERT ON animal_production_records
WHEN NEW.lot_id IS NOT NULL AND length(trim(NEW.lot_id)) > 0
BEGIN
    SELECT CASE WHEN EXISTS (
        SELECT 1 FROM farm_production_lots
        WHERE farm_id = NEW.farm_id AND lot_id = NEW.lot_id
          AND (output_type <> NEW.output_type OR unit_code <> NEW.unit_code)
    ) THEN RAISE(ABORT, 'production lot output type and unit cannot change') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_production_lot_inventory_update
AFTER INSERT ON animal_production_records
WHEN NEW.lot_id IS NOT NULL AND length(trim(NEW.lot_id)) > 0
BEGIN
    INSERT INTO farm_production_lots
        (farm_id, lot_id, output_type, unit_code, quantity_produced, quantity_available,
         quality_weighted_total, first_recorded_hour, last_recorded_hour)
    VALUES (NEW.farm_id, NEW.lot_id, NEW.output_type, NEW.unit_code, NEW.quantity,
            NEW.quantity, NEW.quantity * NEW.quality_score, NEW.simulation_hour, NEW.simulation_hour)
    ON CONFLICT(farm_id, lot_id) DO UPDATE SET
        quantity_produced = farm_production_lots.quantity_produced + excluded.quantity_produced,
        quantity_available = farm_production_lots.quantity_available + excluded.quantity_available,
        quality_weighted_total = farm_production_lots.quality_weighted_total + excluded.quality_weighted_total,
        first_recorded_hour = MIN(farm_production_lots.first_recorded_hour, excluded.first_recorded_hour),
        last_recorded_hour = MAX(farm_production_lots.last_recorded_hour, excluded.last_recorded_hour);
END;

CREATE TABLE IF NOT EXISTS farm_production_lot_sales (
    sale_id TEXT PRIMARY KEY,
    farm_id TEXT NOT NULL,
    lot_id TEXT NOT NULL,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    quantity_sold REAL NOT NULL CHECK (quantity_sold > 0),
    unit_price_decimal TEXT NOT NULL CHECK (CAST(unit_price_decimal AS REAL) > 0),
    total_price_decimal TEXT NOT NULL CHECK (CAST(total_price_decimal AS REAL) > 0),
    currency_code TEXT NOT NULL CHECK (length(currency_code) = 3),
    reference_code TEXT NOT NULL CHECK (length(trim(reference_code)) > 0),
    finance_transaction_id TEXT NOT NULL,
    recorded_at_utc TEXT NOT NULL,
    UNIQUE (farm_id, reference_code),
    FOREIGN KEY (farm_id, lot_id) REFERENCES farm_production_lots(farm_id, lot_id) ON DELETE RESTRICT,
    FOREIGN KEY (farm_id, finance_transaction_id)
        REFERENCES farm_finance_transactions(farm_id, transaction_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_production_lot_sales_time
    ON farm_production_lot_sales(farm_id, simulation_hour, lot_id);

CREATE TRIGGER IF NOT EXISTS trg_production_lot_sale_validate
BEFORE INSERT ON farm_production_lot_sales
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM farm_production_lots
        WHERE farm_id = NEW.farm_id AND lot_id = NEW.lot_id
          AND quantity_available + 0.0000001 >= NEW.quantity_sold
    ) THEN RAISE(ABORT, 'insufficient production lot stock') END;
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM farm_finance_transactions
        WHERE farm_id = NEW.farm_id AND transaction_id = NEW.finance_transaction_id
          AND transaction_type = 4 AND amount_decimal = NEW.total_price_decimal
          AND currency_code = NEW.currency_code AND simulation_hour = NEW.simulation_hour
          AND reference_code = NEW.reference_code
    ) THEN RAISE(ABORT, 'production sale must match its farm finance transaction') END;
    SELECT CASE WHEN NEW.simulation_hour < COALESCE((
        SELECT MAX(simulation_hour) FROM farm_production_lot_sales
        WHERE farm_id = NEW.farm_id AND lot_id = NEW.lot_id
    ), 0) THEN RAISE(ABORT, 'production lot sales must be chronological') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_production_lot_sale_decrement_stock
AFTER INSERT ON farm_production_lot_sales
BEGIN
    UPDATE farm_production_lots
    SET quantity_available = quantity_available - NEW.quantity_sold
    WHERE farm_id = NEW.farm_id AND lot_id = NEW.lot_id;
END;

CREATE TRIGGER IF NOT EXISTS trg_production_lot_sale_no_update
BEFORE UPDATE ON farm_production_lot_sales
BEGIN
    SELECT RAISE(ABORT, 'production lot sales are append-only');
END;
CREATE TRIGGER IF NOT EXISTS trg_production_lot_sale_no_delete
BEFORE DELETE ON farm_production_lot_sales
BEGIN
    SELECT RAISE(ABORT, 'production lot sales are append-only');
END;
