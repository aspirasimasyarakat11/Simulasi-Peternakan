-- Livestock Dynasty / SQLite schema migration 0007
-- Immutable official horse race results, linked to the owner at the time of recording.
CREATE TABLE IF NOT EXISTS horse_race_results (
    race_id TEXT NOT NULL,
    horse_id TEXT NOT NULL,
    farm_id TEXT NOT NULL,
    simulation_hour INTEGER NOT NULL CHECK (simulation_hour >= 0),
    placing INTEGER NOT NULL CHECK (placing >= 1),
    finish_time_seconds REAL NOT NULL CHECK (finish_time_seconds > 0 AND finish_time_seconds < 1000000),
    prize_money_decimal TEXT NOT NULL CHECK (CAST(prize_money_decimal AS REAL) >= 0),
    recorded_at_utc TEXT NOT NULL,
    PRIMARY KEY (race_id, horse_id),
    FOREIGN KEY (horse_id) REFERENCES animals(animal_id) ON DELETE RESTRICT,
    FOREIGN KEY (farm_id) REFERENCES farms(farm_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_horse_career_animal_time
    ON horse_race_results(horse_id, simulation_hour);
CREATE INDEX IF NOT EXISTS idx_horse_career_farm_time
    ON horse_race_results(farm_id, simulation_hour);

CREATE TRIGGER IF NOT EXISTS trg_horse_race_horse_owner
BEFORE INSERT ON horse_race_results
BEGIN
    SELECT CASE WHEN NOT EXISTS (
        SELECT 1 FROM animals
        WHERE animal_id = NEW.horse_id AND species_code = 'horse' AND farm_id = NEW.farm_id
    ) THEN RAISE(ABORT, 'race result horse must belong to the recording farm') END;
END;

CREATE TRIGGER IF NOT EXISTS trg_horse_race_no_update
BEFORE UPDATE ON horse_race_results
BEGIN
    SELECT RAISE(ABORT, 'official horse race results are append-only');
END;
CREATE TRIGGER IF NOT EXISTS trg_horse_race_no_delete
BEFORE DELETE ON horse_race_results
BEGIN
    SELECT RAISE(ABORT, 'official horse race results are append-only');
END;
