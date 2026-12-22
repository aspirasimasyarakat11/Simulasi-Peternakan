-- Livestock Dynasty / SQLite schema migration 0002
-- Durable farm feed stock. Quantities are kilograms as-fed and never negative.
CREATE TABLE IF NOT EXISTS farm_feed_stock (
    farm_id TEXT NOT NULL,
    ingredient_id TEXT NOT NULL CHECK (length(trim(ingredient_id)) > 0),
    quantity_kg_as_fed REAL NOT NULL CHECK (
        quantity_kg_as_fed >= 0 AND quantity_kg_as_fed < 1.0e15
    ),
    updated_at_utc TEXT NOT NULL,
    PRIMARY KEY (farm_id, ingredient_id),
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_farm_feed_stock_ingredient
    ON farm_feed_stock(ingredient_id);
