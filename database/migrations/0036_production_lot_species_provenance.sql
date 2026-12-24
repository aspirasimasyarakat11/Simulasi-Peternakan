-- Livestock Dynasty / SQLite schema migration 0036
-- Preserve species provenance on production lots so sales can be attributed correctly.
ALTER TABLE farm_production_lots
    ADD COLUMN species_code TEXT NULL REFERENCES species(species_code) ON DELETE RESTRICT;

-- Historical lots are attributable only when every recorded animal belongs to one species.
-- Mixed/ambiguous legacy lots deliberately remain NULL rather than being guessed.
UPDATE farm_production_lots
SET species_code = (
    SELECT MIN(a.species_code)
    FROM animal_production_records p
    INNER JOIN animals a ON a.animal_id = p.animal_id
    WHERE p.farm_id = farm_production_lots.farm_id
      AND p.lot_id = farm_production_lots.lot_id
    GROUP BY p.farm_id, p.lot_id
    HAVING COUNT(DISTINCT a.species_code) = 1
);

CREATE INDEX IF NOT EXISTS idx_production_lots_farm_species
    ON farm_production_lots(farm_id, species_code, output_type);

DROP TRIGGER IF EXISTS trg_production_lot_inventory_update;
CREATE TRIGGER trg_production_lot_inventory_update
AFTER INSERT ON animal_production_records
WHEN NEW.lot_id IS NOT NULL AND length(trim(NEW.lot_id)) > 0
BEGIN
    INSERT INTO farm_production_lots
        (farm_id, lot_id, output_type, unit_code, quantity_produced, quantity_available,
         quality_weighted_total, first_recorded_hour, last_recorded_hour, species_code)
    SELECT NEW.farm_id, NEW.lot_id, NEW.output_type, NEW.unit_code, NEW.quantity,
           NEW.quantity, NEW.quantity * NEW.quality_score, NEW.simulation_hour,
           NEW.simulation_hour, a.species_code
    FROM animals a
    WHERE a.animal_id = NEW.animal_id
    ON CONFLICT(farm_id, lot_id) DO UPDATE SET
        quantity_produced = farm_production_lots.quantity_produced + excluded.quantity_produced,
        quantity_available = farm_production_lots.quantity_available + excluded.quantity_available,
        quality_weighted_total = farm_production_lots.quality_weighted_total + excluded.quality_weighted_total,
        first_recorded_hour = MIN(farm_production_lots.first_recorded_hour, excluded.first_recorded_hour),
        last_recorded_hour = MAX(farm_production_lots.last_recorded_hour, excluded.last_recorded_hour);
END;

DROP TRIGGER IF EXISTS trg_production_lot_species_consistency;
CREATE TRIGGER trg_production_lot_species_consistency
BEFORE INSERT ON animal_production_records
WHEN NEW.lot_id IS NOT NULL AND length(trim(NEW.lot_id)) > 0
BEGIN
    SELECT CASE WHEN EXISTS (
        SELECT 1
        FROM farm_production_lots l
        INNER JOIN animals a ON a.animal_id = NEW.animal_id
        WHERE l.farm_id = NEW.farm_id AND l.lot_id = NEW.lot_id
          AND (l.species_code IS NULL OR l.species_code <> a.species_code)
    ) THEN RAISE(ABORT, 'production lot species is unresolved or does not match animal species') END;
END;
