-- Preserve the exact eligibility thresholds used when each mammalian gestation began.
ALTER TABLE mammalian_reproductive_cycles
    ADD COLUMN minimum_female_age_hours INTEGER NULL CHECK (minimum_female_age_hours IS NULL OR minimum_female_age_hours >= 0);
ALTER TABLE mammalian_reproductive_cycles
    ADD COLUMN minimum_male_age_hours INTEGER NULL CHECK (minimum_male_age_hours IS NULL OR minimum_male_age_hours >= 0);
ALTER TABLE mammalian_reproductive_cycles
    ADD COLUMN maximum_female_age_hours INTEGER NULL CHECK (maximum_female_age_hours IS NULL OR maximum_female_age_hours >= 0);
ALTER TABLE mammalian_reproductive_cycles
    ADD COLUMN maximum_male_age_hours INTEGER NULL CHECK (maximum_male_age_hours IS NULL OR maximum_male_age_hours >= 0);
ALTER TABLE mammalian_reproductive_cycles
    ADD COLUMN minimum_health_score REAL NULL CHECK (minimum_health_score IS NULL OR minimum_health_score BETWEEN 0 AND 100);
ALTER TABLE mammalian_reproductive_cycles
    ADD COLUMN maximum_relationship_coefficient REAL NULL CHECK (maximum_relationship_coefficient IS NULL OR maximum_relationship_coefficient BETWEEN 0 AND 1);
ALTER TABLE mammalian_reproductive_cycles
    ADD COLUMN policy_snapshot_status TEXT NOT NULL DEFAULT 'legacy_unrecorded'
        CHECK (policy_snapshot_status IN ('legacy_unrecorded', 'captured'));

CREATE TRIGGER IF NOT EXISTS trg_mammalian_policy_snapshot_insert
BEFORE INSERT ON mammalian_reproductive_cycles
BEGIN
    SELECT CASE WHEN NEW.policy_snapshot_status = 'captured' AND (
        NEW.minimum_female_age_hours IS NULL OR
        NEW.minimum_male_age_hours IS NULL OR
        NEW.maximum_female_age_hours IS NULL OR
        NEW.maximum_male_age_hours IS NULL OR
        NEW.minimum_health_score IS NULL OR
        NEW.maximum_relationship_coefficient IS NULL OR
        NEW.maximum_female_age_hours <= NEW.minimum_female_age_hours OR
        NEW.maximum_male_age_hours <= NEW.minimum_male_age_hours
    ) THEN RAISE(ABORT, 'captured breeding policy snapshot is incomplete or invalid') END;

    SELECT CASE WHEN NEW.policy_snapshot_status = 'legacy_unrecorded' AND (
        NEW.minimum_female_age_hours IS NOT NULL OR
        NEW.minimum_male_age_hours IS NOT NULL OR
        NEW.maximum_female_age_hours IS NOT NULL OR
        NEW.maximum_male_age_hours IS NOT NULL OR
        NEW.minimum_health_score IS NOT NULL OR
        NEW.maximum_relationship_coefficient IS NOT NULL
    ) THEN RAISE(ABORT, 'legacy policy snapshot must not contain partial threshold values') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_mammalian_policy_snapshot_immutable
BEFORE UPDATE OF minimum_female_age_hours, minimum_male_age_hours,
    maximum_female_age_hours, maximum_male_age_hours, minimum_health_score,
    maximum_relationship_coefficient, policy_snapshot_status
ON mammalian_reproductive_cycles
BEGIN
    SELECT RAISE(ABORT, 'breeding eligibility policy snapshot is immutable');
END;


CREATE TRIGGER IF NOT EXISTS trg_mammalian_cycle_policy_parent_age
BEFORE INSERT ON mammalian_reproductive_cycles
WHEN NEW.policy_snapshot_status = 'captured'
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals dam
        WHERE dam.animal_id = NEW.dam_id
          AND dam.birth_time_known = 1
          AND dam.birth_hour <= NEW.started_hour - NEW.minimum_female_age_hours
          AND dam.birth_hour >= NEW.started_hour - NEW.maximum_female_age_hours
    ) THEN RAISE(ABORT, 'dam age is outside the captured breeding policy') END;

    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals sire
        WHERE sire.animal_id = NEW.sire_id
          AND sire.birth_time_known = 1
          AND sire.birth_hour <= NEW.started_hour - NEW.minimum_male_age_hours
          AND sire.birth_hour >= NEW.started_hour - NEW.maximum_male_age_hours
    ) THEN RAISE(ABORT, 'sire age is outside the captured breeding policy') END;
END;
