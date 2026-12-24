-- Defense-in-depth: reject self-nursing even when rows are written outside the domain store.
CREATE TRIGGER IF NOT EXISTS trg_piglet_neonatal_no_self_nursing
BEFORE INSERT ON piglet_neonatal_observations
WHEN NEW.nursing_dam_id IS NOT NULL AND NEW.nursing_dam_id = NEW.piglet_id
BEGIN
    SELECT RAISE(ABORT, 'a piglet cannot be its own nursing dam');
END;
