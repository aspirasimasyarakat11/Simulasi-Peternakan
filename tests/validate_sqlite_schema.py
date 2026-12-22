#!/usr/bin/env python3
"""Validate the initial SQLite schema with the Python standard library only."""
from pathlib import Path
import sqlite3

ROOT = Path(__file__).resolve().parents[1]
MIGRATION = ROOT / "database" / "migrations" / "0001_core_schema.sql"

def expect_integrity_error(connection, statement):
    try:
        connection.execute(statement)
    except sqlite3.IntegrityError:
        return
    raise AssertionError(f"Expected SQLite integrity failure: {statement}")

def main():
    connection = sqlite3.connect(":memory:")
    connection.execute("PRAGMA foreign_keys = ON")
    connection.executescript(MIGRATION.read_text(encoding="utf-8"))
    species = {row[0] for row in connection.execute(
        "SELECT species_code FROM species WHERE is_playable = 1"
    )}
    assert species == {"cattle", "chicken", "goat", "sheep", "pig", "duck", "horse"}

    connection.execute("INSERT INTO farms VALUES ('farm-1', 'Validation Farm', '2026-12-23T00:00:00Z')")
    connection.execute("INSERT INTO breeds (breed_id, species_code, display_name) VALUES ('bali', 'cattle', 'Bali')")
    connection.execute("INSERT INTO breeds (breed_id, species_code, display_name) VALUES ('kampung', 'chicken', 'Kampung')")
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
        VALUES ('animal-1', 'cattle', 'bali', 'farm-1', 1, 0, '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, dam_id, created_at_utc)
        VALUES ('animal-2', 'cattle', 'bali', 'farm-1', 0, 1, 'animal-1', '2026-12-23T00:00:00Z')""")

    expect_integrity_error(connection, """INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
        VALUES ('bad-breed', 'cattle', 'missing', 'farm-1', 1, 0, '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
        VALUES ('bad-hour', 'cattle', 'bali', 'farm-1', 1, -1, '2026-12-23T00:00:00Z')""")


    expect_integrity_error(connection, """INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
        VALUES ('wrong-breed-species', 'cattle', 'kampung', 'farm-1', 1, 0, '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
        VALUES ('chicken-parent', 'chicken', 'kampung', 'farm-1', 1, 0, '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, dam_id, created_at_utc)
        VALUES ('cross-species-offspring', 'cattle', 'bali', 'farm-1', 0, 2, 'chicken-parent', '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
        VALUES ('bull-parent', 'cattle', 'bali', 'farm-1', 2, 1, '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, dam_id, created_at_utc)
        VALUES ('male-dam-offspring', 'cattle', 'bali', 'farm-1', 0, 2, 'bull-parent', '2026-12-23T00:00:00Z')""")

    event = ("event-1", "animal", "animal-1", 1, "AnimalRegistered", 1, 0,
             "2026-12-23T00:00:00Z", "{}")
    connection.execute("""INSERT INTO animal_events
        (event_id, aggregate_type, aggregate_id, aggregate_sequence, event_type,
         schema_version, simulation_hour, recorded_at_utc, payload_json)
        VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)""", event)
    expect_integrity_error(connection, """INSERT INTO animal_events
        (event_id, aggregate_type, aggregate_id, aggregate_sequence, event_type,
         schema_version, simulation_hour, recorded_at_utc, payload_json)
        VALUES ('event-2', 'animal', 'animal-1', 1, 'DuplicateSequence', 1, 1,
                '2026-12-23T00:00:00Z', '{}')""")
    assert connection.execute("PRAGMA foreign_key_check").fetchall() == []
    print("SQLite schema validation passed: seven species, lineage/FKs, CHECK constraints, event ordering.")
    connection.close()

if __name__ == "__main__":
    main()
