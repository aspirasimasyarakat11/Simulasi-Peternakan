#!/usr/bin/env python3
"""Validate the initial SQLite schema with the Python standard library only."""
from pathlib import Path
import sqlite3

ROOT = Path(__file__).resolve().parents[1]
MIGRATION = ROOT / "database" / "migrations" / "0001_core_schema.sql"
FEED_MIGRATION = ROOT / "database" / "migrations" / "0002_farm_feed_stock.sql"
FINANCE_MIGRATION = ROOT / "database" / "migrations" / "0003_farm_finance_ledger.sql"
PRODUCTION_MIGRATION = ROOT / "database" / "migrations" / "0004_animal_production_records.sql"
HEALTH_MIGRATION = ROOT / "database" / "migrations" / "0005_animal_health_history.sql"
GENETICS_MIGRATION = ROOT / "database" / "migrations" / "0006_animal_genetics.sql"
HORSE_MIGRATION = ROOT / "database" / "migrations" / "0007_horse_career_results.sql"
BUILDING_MIGRATION = ROOT / "database" / "migrations" / "0008_building_blueprints.sql"
OWNERSHIP_MIGRATION = ROOT / "database" / "migrations" / "0009_animal_ownership.sql"
PRODUCTION_LOT_MIGRATION = ROOT / "database" / "migrations" / "0010_production_lot_inventory.sql"
PRODUCTION_LOT_SPECIES_MIGRATION = ROOT / "database" / "migrations" / "0036_production_lot_species_provenance.sql"
BUILDING_INSTANCE_MIGRATION = ROOT / "database" / "migrations" / "0011_farm_building_instances.sql"
STAFF_MIGRATION = ROOT / "database" / "migrations" / "0012_farm_staff_payroll.sql"
STAFF_ASSIGNMENT_MIGRATION = ROOT / "database" / "migrations" / "0013_staff_assignments.sql"
FEED_HISTORY_MIGRATION = ROOT / "database" / "migrations" / "0014_animal_feed_consumption_history.sql"
FEED_DISAPPEARANCE_MIGRATION = ROOT / "database" / "migrations" / "0015_animal_feed_disappearance_history.sql"
TREATMENT_MIGRATION = ROOT / "database" / "migrations" / "0016_animal_treatment_cost_history.sql"
BIRTH_TIME_MIGRATION = ROOT / "database" / "migrations" / "0017_animal_birth_time_confidence.sql"
FEED_INGREDIENT_MIGRATION = ROOT / "database" / "migrations" / "0018_farm_feed_ingredient_profiles.sql"
PROTOTYPE_BUILDING_MIGRATION = ROOT / "database" / "migrations" / "0019_prototype_scene_buildings.sql"
PIGLET_NEONATAL_MIGRATION = ROOT / "database" / "migrations" / "0033_piglet_neonatal_observations.sql"

def expect_integrity_error(connection, statement):
    try:
        connection.execute(statement)
    except sqlite3.IntegrityError:
        return
    raise AssertionError(f"Expected SQLite integrity failure: {statement}")

# Feed-history schema checks use the same nutrient-unit column names as migration 0014.

def main():
    connection = sqlite3.connect(":memory:")
    connection.execute("PRAGMA foreign_keys = ON")
    connection.executescript(MIGRATION.read_text(encoding="utf-8"))
    connection.executescript(FEED_MIGRATION.read_text(encoding="utf-8"))
    connection.executescript(FINANCE_MIGRATION.read_text(encoding="utf-8"))
    connection.executescript(PRODUCTION_MIGRATION.read_text(encoding="utf-8"))
    connection.executescript(HEALTH_MIGRATION.read_text(encoding="utf-8"))
    connection.executescript(GENETICS_MIGRATION.read_text(encoding="utf-8"))
    connection.executescript(HORSE_MIGRATION.read_text(encoding="utf-8"))
    connection.executescript(BUILDING_MIGRATION.read_text(encoding="utf-8"))
    species = {row[0] for row in connection.execute(
        "SELECT species_code FROM species WHERE is_playable = 1"
    )}
    assert species == {"cattle", "chicken", "goat", "sheep", "pig", "duck", "horse"}

    connection.execute("INSERT INTO farms VALUES ('farm-1', 'Validation Farm', '2026-12-23T00:00:00Z')")
    connection.execute("INSERT INTO farms VALUES ('farm-2', 'Other Validation Farm', '2026-12-23T00:00:00Z')")
    connection.execute("INSERT INTO breeds (breed_id, species_code, display_name) VALUES ('bali', 'cattle', 'Bali')")
    connection.execute("INSERT INTO breeds (breed_id, species_code, display_name) VALUES ('kampung', 'chicken', 'Kampung')")
    connection.execute("INSERT INTO breeds (breed_id, species_code, display_name) VALUES ('thoroughbred', 'horse', 'Thoroughbred')")
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
        VALUES ('animal-1', 'cattle', 'bali', 'farm-1', 1, 0, '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, dam_id, created_at_utc)
        VALUES ('animal-2', 'cattle', 'bali', 'farm-1', 0, 1, 'animal-1', '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
        VALUES ('horse-1', 'horse', 'thoroughbred', 'farm-1', 2, 1, '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
        VALUES ('horse-2', 'horse', 'thoroughbred', 'farm-1', 1, 1, '2026-12-23T00:00:00Z')""")
    connection.executescript(OWNERSHIP_MIGRATION.read_text(encoding="utf-8"))
    connection.executescript(BIRTH_TIME_MIGRATION.read_text(encoding="utf-8"))
    connection.executescript((ROOT / "database" / "migrations" / "0032_astra_care_assessment_history.sql").read_text(encoding="utf-8"))
    connection.executescript(PIGLET_NEONATAL_MIGRATION.read_text(encoding="utf-8"))
    connection.execute("INSERT INTO breeds (breed_id, species_code, display_name) VALUES ('landrace', 'pig', 'Landrace')")
    connection.execute("INSERT INTO breeds (breed_id, species_code, display_name) VALUES ('duroc', 'pig', 'Duroc')")
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
        VALUES ('pig-sow', 'pig', 'landrace', 'farm-1', 1, 10, '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
        VALUES ('pig-boar', 'pig', 'duroc', 'farm-1', 2, 10, '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, dam_id, sire_id, created_at_utc)
        VALUES ('piglet-1', 'pig', 'landrace', 'farm-1', 1, 100, 'pig-sow', 'pig-boar',
                '2026-12-23T00:00:00Z')""")
    connection.execute("INSERT INTO animal_current_ownership (animal_id, farm_id) VALUES ('pig-sow', 'farm-1')")
    connection.execute("INSERT INTO animal_current_ownership (animal_id, farm_id) VALUES ('pig-boar', 'farm-1')")
    connection.execute("INSERT INTO animal_current_ownership (animal_id, farm_id) VALUES ('piglet-1', 'farm-1')")
    connection.execute("""INSERT INTO piglet_neonatal_observations
        (piglet_id, farm_id, birth_hour, recorded_hour, birth_weight_kg, vigor_observation_code,
         first_colostrum_hour, colostrum_volume_ml, colostrum_brix_percent, nursing_dam_id,
         survival_observation_code, notes, created_at_utc)
        VALUES ('piglet-1', 'farm-1', 100, 102, 1.4, 'alert', 101, 220, 22.5, 'pig-sow',
                'alive_observed', 'first nursing observation', '2026-12-23T00:00:00Z')""")
    assert connection.execute("SELECT count(*) FROM piglet_neonatal_observations WHERE farm_id='farm-1'").fetchone()[0] == 1
    expect_integrity_error(connection, """INSERT INTO piglet_neonatal_observations
        (piglet_id, farm_id, birth_hour, recorded_hour, vigor_observation_code,
         nursing_dam_id, survival_observation_code, created_at_utc)
        VALUES ('piglet-1', 'farm-1', 100, 103, 'alert', 'pig-boar',
                'alive_observed', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """UPDATE piglet_neonatal_observations
        SET vigor_observation_code='weak_observed' WHERE piglet_id='piglet-1'""")

    connection.execute("""INSERT INTO animal_health_observations
        (observation_id, farm_id, animal_id, simulation_hour, sign_code, severity, recorded_at_utc)
        VALUES ('obs-astra-1', 'farm-1', 'animal-1', 12, 'reduced_appetite_observed', 2,
                '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO astra_care_assessments
        (assessment_id, queue_snapshot_id, farm_id, animal_id, species_code, action_code,
         assessed_hour, welfare_risk, time_urgency, evidence_confidence, assessment_reference,
         queue_position, engine_version, created_at_utc)
        VALUES ('astra-assessment-1', 'astra-queue-1', 'farm-1', 'animal-1', 'cattle',
                'check_feed_access', 13, 0.4, 0.7, 0.8, 'operator-assessment-1',
                1, 'astra-care-priority/1', '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO astra_care_assessment_sources
        (assessment_id, observation_id) VALUES ('astra-assessment-1', 'obs-astra-1')""")
    assert connection.execute("""SELECT count(*) FROM astra_care_assessment_sources
        WHERE assessment_id='astra-assessment-1'""").fetchone()[0] == 1
    expect_integrity_error(connection, """UPDATE astra_care_assessments
        SET welfare_risk=0.9 WHERE assessment_id='astra-assessment-1'""")
    expect_integrity_error(connection, """DELETE FROM astra_care_assessments
        WHERE assessment_id='astra-assessment-1'""")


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
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
        VALUES ('chicken-rooster', 'chicken', 'kampung', 'farm-1', 2, 0, '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, dam_id, sire_id, created_at_utc)
        VALUES ('chicken-hatchling', 'chicken', 'kampung', 'farm-1', 1, 526,
                'chicken-parent', 'chicken-rooster', '2026-12-23T00:00:00Z')""")
    connection.execute("INSERT INTO animal_current_ownership (animal_id, farm_id) VALUES ('chicken-parent', 'farm-1')")
    connection.execute("INSERT INTO animal_current_ownership (animal_id, farm_id) VALUES ('chicken-rooster', 'farm-1')")
    connection.execute("INSERT INTO animal_current_ownership (animal_id, farm_id) VALUES ('chicken-hatchling', 'farm-1')")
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
    connection.execute("INSERT INTO farm_feed_stock VALUES ('farm-1', 'hay', 125.5, '2026-12-23T00:00:00Z')")
    connection.execute("""UPDATE farm_feed_stock SET quantity_kg_as_fed = quantity_kg_as_fed - 25
        WHERE farm_id = 'farm-1' AND ingredient_id = 'hay'""")
    assert connection.execute("SELECT quantity_kg_as_fed FROM farm_feed_stock WHERE farm_id='farm-1' AND ingredient_id='hay'").fetchone()[0] == 100.5
    expect_integrity_error(connection, """INSERT INTO farm_feed_stock
        VALUES ('missing-farm', 'hay', 1, '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO farm_feed_stock
        VALUES ('farm-1', 'bad-negative', -1, '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO farm_finance_transactions
        (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
         amount_decimal, currency_code, description, reference_code, balance_after_decimal)
        VALUES ('farm-1', 1, 'finance-1', 0, 0, '100000', 'IDR',
                'Opening balance', NULL, '100000')""")
    connection.execute("""INSERT INTO farm_finance_transactions
        (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
         amount_decimal, currency_code, description, reference_code, balance_after_decimal)
        VALUES ('farm-1', 2, 'finance-2', 1, 3, '12500', 'IDR',
                'Feed purchase', 'invoice-1', '87500')""")
    expect_integrity_error(connection, """INSERT INTO farm_finance_transactions
        (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
         amount_decimal, currency_code, description, reference_code, balance_after_decimal)
        VALUES ('farm-1', 3, 'finance-3', 2, 3, '100', 'IDR',
                'Duplicate reference', 'invoice-1', '87400')""")
    expect_integrity_error(connection, """INSERT INTO farm_finance_transactions
        (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
         amount_decimal, currency_code, description, reference_code, balance_after_decimal)
        VALUES ('farm-1', 3, 'finance-4', 2, 3, '100', 'IDR',
                'Negative balance', 'invoice-2', '-100')""")
    connection.execute("INSERT INTO farms VALUES ('farm-other', 'Other Farm', '2026-12-23T00:00:00Z')")
    connection.execute("INSERT INTO breeds (breed_id, species_code, display_name) VALUES ('boer', 'goat', 'Boer')")
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
        VALUES ('goat-1', 'goat', 'boer', 'farm-1', 1, 0, '2026-12-23T00:00:00Z')""")
    connection.execute("INSERT INTO animal_current_ownership (animal_id, farm_id) VALUES ('goat-1', 'farm-1')")
    connection.execute("""INSERT INTO animal_production_records
        (record_id, farm_id, animal_id, simulation_hour, output_type, quantity,
         unit_code, quality_score, lot_id, recorded_at_utc)
        VALUES ('goat-production-1', 'farm-1', 'goat-1', 24, 0, 8, 'l', 91,
                'goat-milk-lot', '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO animal_production_records
        (record_id, farm_id, animal_id, simulation_hour, output_type, quantity,
         unit_code, quality_score, lot_id, recorded_at_utc)
        VALUES ('cattle-mixed-production', 'farm-1', 'animal-1', 25, 0, 3, 'l', 88,
                'mixed-milk-lot', '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO animal_production_records
        (record_id, farm_id, animal_id, simulation_hour, output_type, quantity,
         unit_code, quality_score, lot_id, recorded_at_utc)
        VALUES ('goat-mixed-production', 'farm-1', 'goat-1', 26, 0, 2, 'l', 90,
                'mixed-milk-lot', '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO animal_production_records
        (record_id, farm_id, animal_id, simulation_hour, output_type, quantity,
         unit_code, quality_score, lot_id, production_stage_code, notes, recorded_at_utc)
        VALUES ('production-1', 'farm-1', 'animal-1', 24, 0, 12.5, 'l', 86.5,
                'milk-lot-1', 'mid-lactation', 'morning milking', '2026-12-23T00:00:00Z')""")
    connection.executescript(PRODUCTION_LOT_MIGRATION.read_text(encoding="utf-8"))
    connection.executescript(PRODUCTION_LOT_SPECIES_MIGRATION.read_text(encoding="utf-8"))
    assert connection.execute("SELECT species_code FROM farm_production_lots WHERE farm_id='farm-1' AND lot_id='milk-lot-1'").fetchone()[0] == "cattle"
    assert connection.execute("SELECT species_code FROM farm_production_lots WHERE farm_id='farm-1' AND lot_id='goat-milk-lot'").fetchone()[0] == "goat"
    assert connection.execute("SELECT species_code FROM farm_production_lots WHERE farm_id='farm-1' AND lot_id='mixed-milk-lot'").fetchone()[0] is None
    lot = connection.execute("""SELECT quantity_produced, quantity_available,
        quality_weighted_total FROM farm_production_lots
        WHERE farm_id='farm-1' AND lot_id='milk-lot-1'""").fetchone()
    assert lot == (12.5, 12.5, 12.5 * 86.5)
    expect_integrity_error(connection, """INSERT INTO animal_production_records
        (record_id, farm_id, animal_id, simulation_hour, output_type, quantity,
         unit_code, quality_score, lot_id, recorded_at_utc)
        VALUES ('production-mismatch', 'farm-1', 'animal-1', 25, 1, 2, 'count', 80,
                'milk-lot-1', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO animal_production_records
        (record_id, farm_id, animal_id, simulation_hour, output_type, quantity,
         unit_code, quality_score, lot_id, recorded_at_utc)
        VALUES ('production-wrong-species-lot', 'farm-1', 'goat-1', 27, 0, 1, 'l', 90,
                'milk-lot-1', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO animal_production_records
        (record_id, farm_id, animal_id, simulation_hour, output_type, quantity,
         unit_code, quality_score, lot_id, recorded_at_utc)
        VALUES ('production-unresolved-lot', 'farm-1', 'animal-1', 27, 0, 1, 'l', 90,
                'mixed-milk-lot', '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO farm_finance_transactions
        (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
         amount_decimal, currency_code, description, reference_code, balance_after_decimal)
        VALUES ('farm-1', 3, 'finance-lot-sale', 30, 4, '1000', 'IDR',
                'Production lot sale', 'lot-sale-1', '88500')""")
    connection.execute("""INSERT INTO farm_production_lot_sales
        (sale_id, farm_id, lot_id, simulation_hour, quantity_sold, unit_price_decimal,
         total_price_decimal, currency_code, reference_code, finance_transaction_id, recorded_at_utc)
        VALUES ('lot-sale-1', 'farm-1', 'milk-lot-1', 30, 2, '500', '1000',
                'IDR', 'lot-sale-1', 'finance-lot-sale', '2026-12-23T00:00:00Z')""")
    assert connection.execute("""SELECT quantity_available FROM farm_production_lots
        WHERE farm_id='farm-1' AND lot_id='milk-lot-1'""").fetchone()[0] == 10.5
    connection.execute("""INSERT INTO farm_finance_transactions
        (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
         amount_decimal, currency_code, description, reference_code, balance_after_decimal)
        VALUES ('farm-1', 4, 'finance-lot-sale-2', 31, 4, '10000', 'IDR',
                'Production lot sale attempt', 'lot-sale-2', '98500')""")
    expect_integrity_error(connection, """INSERT INTO farm_production_lot_sales
        (sale_id, farm_id, lot_id, simulation_hour, quantity_sold, unit_price_decimal,
         total_price_decimal, currency_code, reference_code, finance_transaction_id, recorded_at_utc)
        VALUES ('lot-sale-too-much', 'farm-1', 'milk-lot-1', 31, 20, '500', '10000',
                'IDR', 'lot-sale-2', 'finance-lot-sale-2', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """UPDATE farm_production_lot_sales
        SET quantity_sold=1 WHERE sale_id='lot-sale-1'""")
    expect_integrity_error(connection, """INSERT INTO animal_production_records
        (record_id, farm_id, animal_id, simulation_hour, output_type, quantity,
         unit_code, quality_score, recorded_at_utc)
        VALUES ('production-wrong-farm', 'farm-other', 'animal-2', 25, 1, 4, 'kg', 80,
                '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """UPDATE animal_production_records
        SET quantity = 99 WHERE record_id = 'production-1'""")
    expect_integrity_error(connection, """DELETE FROM animal_production_records
        WHERE record_id = 'production-1'""")
    connection.execute("""INSERT INTO animal_condition_snapshots
        (farm_id, animal_id, simulation_hour, live_weight_kg, body_condition_score,
         health_score, hydration_score, stress_score, recorded_at_utc)
        VALUES ('farm-1', 'animal-1', 30, 412.5, 3.25, 92, 88, 12, '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO animal_condition_snapshots
        (farm_id, animal_id, simulation_hour, live_weight_kg, body_condition_score,
         health_score, hydration_score, stress_score, recorded_at_utc)
        VALUES ('farm-1', 'animal-1', 30, 413, 3.3, 93, 89, 10, '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO animal_condition_snapshots
        (farm_id, animal_id, simulation_hour, live_weight_kg, body_condition_score,
         health_score, hydration_score, stress_score, recorded_at_utc)
        VALUES ('farm-other', 'animal-1', 31, 413, 3.3, 93, 89, 10, '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """UPDATE animal_condition_snapshots
        SET health_score = 10 WHERE animal_id = 'animal-1'""")
    connection.execute("""INSERT INTO animal_health_observations
        (observation_id, farm_id, animal_id, simulation_hour, sign_code, severity,
         notes, recorded_by, recorded_at_utc)
        VALUES ('health-1', 'farm-1', 'animal-1', 31, 'reduced-appetite', 2,
                'Below normal intake', 'Farm manager', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO animal_health_observations
        (observation_id, farm_id, animal_id, simulation_hour, sign_code, severity, recorded_at_utc)
        VALUES ('health-wrong-farm', 'farm-other', 'animal-1', 32, 'cough', 1,
                '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """DELETE FROM animal_health_observations
        WHERE observation_id = 'health-1'""")
    connection.execute("""INSERT INTO animal_genotype_loci
        (animal_id, species_code, locus_id, maternal_allele, paternal_allele, recorded_at_utc)
        VALUES ('animal-1', 'cattle', 'coat-colour', 'black', 'red', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO animal_genotype_loci
        (animal_id, species_code, locus_id, maternal_allele, paternal_allele, recorded_at_utc)
        VALUES ('animal-1', 'chicken', 'feather', 'A', 'B', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """UPDATE animal_genotype_loci
        SET maternal_allele = 'white' WHERE animal_id = 'animal-1'""")
    connection.execute("""INSERT INTO animal_genetic_evaluations
        (animal_id, species_code, simulation_hour, trait_id, trait_value, recorded_at_utc)
        VALUES ('animal-1', 'cattle', 40, 'milk-yield-index', 3.4, '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO animal_genetic_evaluations
        (animal_id, species_code, simulation_hour, trait_id, trait_value, recorded_at_utc)
        VALUES ('animal-1', 'chicken', 40, 'egg-yield-index', 1.2, '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """DELETE FROM animal_genetic_evaluations
        WHERE animal_id = 'animal-1' AND trait_id = 'milk-yield-index'""")
    connection.execute("""INSERT INTO horse_race_results
        (race_id, horse_id, farm_id, simulation_hour, placing, finish_time_seconds,
         prize_money_decimal, recorded_at_utc)
        VALUES ('race-1', 'horse-1', 'farm-1', 50, 1, 66.67, '600', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO horse_race_results
        (race_id, horse_id, farm_id, simulation_hour, placing, finish_time_seconds,
         prize_money_decimal, recorded_at_utc)
        VALUES ('race-wrong-species', 'animal-1', 'farm-1', 51, 1, 70, '100', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO horse_race_results
        (race_id, horse_id, farm_id, simulation_hour, placing, finish_time_seconds,
         prize_money_decimal, recorded_at_utc)
        VALUES ('race-wrong-owner', 'horse-1', 'farm-other', 51, 1, 70, '100', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """UPDATE horse_race_results
        SET placing = 2 WHERE race_id = 'race-1'""")
    connection.execute("""INSERT INTO building_blueprints
        (blueprint_id, farm_id, name, species_code, construction_mode,
         usable_floor_area_m2, feeder_length_cm, water_access_points, ventilation_score,
         has_dry_bedding, shade_percent, design_capacity_limit,
         complexity_surcharge_rate, design_fee, saved_at_utc)
        VALUES ('blueprint-1', 'farm-1', 'Dairy Barn', 'cattle', 1,
                120, 150, 8, 75, 1, 60, 30, '0.15', '500000',
                '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO building_blueprint_materials
        (blueprint_id, line_index, material_code, quantity_decimal, unit_cost_decimal)
        VALUES ('blueprint-1', 0, 'concrete', '20', '50000')""")
    connection.execute("""INSERT INTO building_blueprint_labor
        (blueprint_id, line_index, skill_code, hours_decimal, hourly_rate_decimal)
        VALUES ('blueprint-1', 0, 'masonry', '12', '80000')""")
    connection.executescript(BUILDING_INSTANCE_MIGRATION.read_text(encoding="utf-8"))
    connection.execute("""INSERT INTO farm_building_instances
        (instance_id, farm_id, blueprint_id, position_x, position_z, rotation_degrees,
         construction_progress, structural_condition, is_operational, placed_hour, last_updated_hour)
        VALUES ('building-1', 'farm-1', 'blueprint-1', 10, 20, 90, 100, 100, 1, 50, 50)""")
    connection.execute("""UPDATE farm_building_instances
        SET structural_condition=82, last_updated_hour=60
        WHERE instance_id='building-1'""")
    assert connection.execute("""SELECT COUNT(*) FROM farm_building_state_history
        WHERE instance_id='building-1'""").fetchone()[0] == 2
    expect_integrity_error(connection, """UPDATE farm_building_instances
        SET construction_progress=90, last_updated_hour=70 WHERE instance_id='building-1'""")
    expect_integrity_error(connection, """UPDATE farm_building_state_history
        SET structural_condition=1 WHERE instance_id='building-1' AND simulation_hour=50""")
    expect_integrity_error(connection, """INSERT INTO farm_building_instances
        (instance_id, farm_id, blueprint_id, position_x, position_z, rotation_degrees,
         construction_progress, structural_condition, is_operational, placed_hour, last_updated_hour)
        VALUES ('building-wrong-farm', 'farm-other', 'blueprint-1', 0, 0, 0, 100, 100, 1, 50, 50)""")
    expect_integrity_error(connection, """UPDATE building_blueprints
        SET design_capacity_limit = 1 WHERE blueprint_id = 'blueprint-1'""")
    expect_integrity_error(connection, """UPDATE building_blueprint_materials
        SET quantity_decimal = '1' WHERE blueprint_id = 'blueprint-1'""")
    expect_integrity_error(connection, """DELETE FROM building_blueprint_labor
        WHERE blueprint_id = 'blueprint-1'""")
    expect_integrity_error(connection, """INSERT INTO building_blueprints
        (blueprint_id, farm_id, name, species_code, construction_mode,
         usable_floor_area_m2, feeder_length_cm, water_access_points, ventilation_score,
         has_dry_bedding, shade_percent, design_capacity_limit,
         complexity_surcharge_rate, design_fee, saved_at_utc)
        VALUES ('blueprint-bad', 'farm-1', 'Bad Species', 'bees', 0,
                100, 100, 4, 50, 1, 50, 10, '0', '0', '2026-12-23T00:00:00Z')""")
    assert connection.execute("SELECT farm_id FROM animal_current_ownership WHERE animal_id='animal-2'").fetchone()[0] == "farm-1"
    connection.execute("""INSERT INTO animal_ownership_transfers
        (transfer_id, animal_id, previous_owner_farm_id, new_owner_farm_id,
         simulation_hour, reference_code, recorded_at_utc)
        VALUES ('transfer-1', 'animal-2', 'farm-1', 'farm-other', 60,
                'sale-1', '2026-12-23T00:00:00Z')""")
    connection.execute("""UPDATE animal_current_ownership SET farm_id='farm-other'
        WHERE animal_id='animal-2' AND farm_id='farm-1'""")
    assert connection.execute("SELECT farm_id FROM animal_current_ownership WHERE animal_id='animal-2'").fetchone()[0] == "farm-other"
    assert connection.execute("SELECT farm_id FROM animals WHERE animal_id='animal-2'").fetchone()[0] == "farm-1"
    expect_integrity_error(connection, """INSERT INTO animal_ownership_transfers
        (transfer_id, animal_id, previous_owner_farm_id, new_owner_farm_id,
         simulation_hour, reference_code, recorded_at_utc)
        VALUES ('transfer-wrong-owner', 'animal-2', 'farm-1', 'farm-other', 61,
                'sale-2', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """UPDATE animal_ownership_transfers
        SET reference_code='edited' WHERE transfer_id='transfer-1'""")
    expect_integrity_error(connection, """INSERT INTO animal_ownership_transfers
        (transfer_id, animal_id, previous_owner_farm_id, new_owner_farm_id,
         simulation_hour, reference_code, recorded_at_utc)
        VALUES ('transfer-out-of-order', 'animal-2', 'farm-other', 'farm-1', 59,
                'sale-old', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """UPDATE animal_current_ownership
        SET farm_id='farm-1' WHERE animal_id='animal-2'""")
    expect_integrity_error(connection, """INSERT INTO animal_production_records
        (record_id, farm_id, animal_id, simulation_hour, output_type, quantity,
         unit_code, quality_score, recorded_at_utc)
        VALUES ('production-old-owner', 'farm-1', 'animal-2', 62, 3, 5, 'kg', 70,
                '2026-12-23T00:00:00Z')""")
    connection.executescript(STAFF_MIGRATION.read_text(encoding="utf-8"))
    connection.execute("""INSERT INTO farm_staff_members
        (staff_id, farm_id, display_name, role_code, skill_level, daily_wage_decimal,
         hired_hour, is_active, last_paid_hour, last_updated_hour, created_at_utc)
        VALUES ('staff-1', 'farm-1', 'Farm Manager', 'farm_manager', 90, '1000',
                0, 1, NULL, 0, '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO farm_staff_members
        (staff_id, farm_id, display_name, role_code, skill_level, daily_wage_decimal,
         hired_hour, is_active, last_paid_hour, last_updated_hour, created_at_utc)
        VALUES ('staff-2', 'farm-1', 'Caretaker', 'animal_caretaker', 70, '600',
                0, 1, NULL, 0, '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO farm_finance_transactions
        (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
         amount_decimal, currency_code, description, reference_code, balance_after_decimal)
        VALUES ('farm-1', 5, 'staff-finance-1', 48, 7, '2000', 'IDR',
                'Daily wages: Farm Manager', 'payroll-staff-1', '96500')""")
    connection.execute("""INSERT INTO farm_staff_payroll
        (payroll_id, staff_id, farm_id, paid_at_hour, amount_decimal, days_paid,
         currency_code, finance_transaction_id, reference_code, recorded_at_utc)
        VALUES ('payroll-1', 'staff-1', 'farm-1', 48, '2000', 2, 'IDR',
                'staff-finance-1', 'payroll-staff-1', '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO farm_finance_transactions
        (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
         amount_decimal, currency_code, description, reference_code, balance_after_decimal)
        VALUES ('farm-1', 6, 'staff-finance-2', 48, 7, '1200', 'IDR',
                'Daily wages: Caretaker', 'payroll-staff-2', '95300')""")
    connection.execute("""INSERT INTO farm_staff_payroll
        (payroll_id, staff_id, farm_id, paid_at_hour, amount_decimal, days_paid,
         currency_code, finance_transaction_id, reference_code, recorded_at_utc)
        VALUES ('payroll-2', 'staff-2', 'farm-1', 48, '1200', 2, 'IDR',
                'staff-finance-2', 'payroll-staff-2', '2026-12-23T00:00:00Z')""")
    assert connection.execute("SELECT last_paid_hour FROM farm_staff_members WHERE staff_id='staff-1'").fetchone()[0] == 48
    connection.execute("""UPDATE farm_staff_members SET role_code='senior_caretaker',
        skill_level=82, daily_wage_decimal='750', last_updated_hour=50
        WHERE staff_id='staff-2'""")
    assert connection.execute("SELECT COUNT(*) FROM farm_staff_history WHERE staff_id='staff-2'").fetchone()[0] == 2
    expect_integrity_error(connection, """INSERT INTO farm_staff_payroll
        (payroll_id, staff_id, farm_id, paid_at_hour, amount_decimal, days_paid,
         currency_code, finance_transaction_id, reference_code, recorded_at_utc)
        VALUES ('payroll-duplicate', 'staff-1', 'farm-1', 48, '2000', 2, 'IDR',
                'staff-finance-1', 'payroll-duplicate', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """UPDATE farm_staff_payroll
        SET amount_decimal='1' WHERE payroll_id='payroll-1'""")
    expect_integrity_error(connection, """DELETE FROM farm_staff_members WHERE staff_id='staff-1'""")
    connection.execute("""INSERT INTO farm_staff_members
        (staff_id, farm_id, display_name, role_code, skill_level, daily_wage_decimal,
         hired_hour, is_active, last_paid_hour, last_updated_hour, created_at_utc)
        VALUES ('staff-3', 'farm-1', 'Seasonal Worker', 'seasonal', 55, '200',
                0, 1, NULL, 0, '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO farm_finance_transactions
        (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
         amount_decimal, currency_code, description, reference_code, balance_after_decimal)
        VALUES ('farm-1', 7, 'staff-finance-3', 48, 7, '400', 'IDR',
                'Daily wages: Seasonal Worker', 'payroll-staff-3', '94900')""")
    connection.execute("""INSERT INTO farm_staff_payroll
        (payroll_id, staff_id, farm_id, paid_at_hour, amount_decimal, days_paid,
         currency_code, finance_transaction_id, reference_code, recorded_at_utc)
        VALUES ('payroll-3', 'staff-3', 'farm-1', 48, '400', 2, 'IDR',
                'staff-finance-3', 'payroll-staff-3', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """UPDATE farm_staff_members
        SET role_code='backdated', last_updated_hour=30 WHERE staff_id='staff-3'""")
    connection.executescript(STAFF_ASSIGNMENT_MIGRATION.read_text(encoding="utf-8"))
    connection.executescript(FEED_HISTORY_MIGRATION.read_text(encoding="utf-8"))
    connection.executescript(FEED_DISAPPEARANCE_MIGRATION.read_text(encoding="utf-8"))
    connection.executescript(TREATMENT_MIGRATION.read_text(encoding="utf-8"))

    connection.executescript(FEED_INGREDIENT_MIGRATION.read_text(encoding="utf-8"))
    connection.executescript(PROTOTYPE_BUILDING_MIGRATION.read_text(encoding="utf-8"))
    assert connection.execute("SELECT birth_time_known FROM animals WHERE animal_id='animal-1'").fetchone()[0] == 1
    connection.execute("UPDATE animals SET birth_time_known = 0 WHERE animal_id = 'animal-2'")
    assert connection.execute("SELECT birth_time_known FROM animals WHERE animal_id='animal-2'").fetchone()[0] == 0
    expect_integrity_error(connection, "UPDATE animals SET birth_time_known = 2 WHERE animal_id = 'animal-2'")
    connection.execute("INSERT INTO farm_feed_ingredient_profiles (farm_id, ingredient_id, dry_matter_fraction, metabolizable_energy_mj_per_kg_dm, crude_protein_grams_per_kg_dm, crude_fiber_grams_per_kg_dm, calcium_grams_per_kg_dm, phosphorus_grams_per_kg_dm, cost_per_kg_as_fed_decimal, currency_code, source_reference, updated_at_utc) VALUES ('farm-1', 'hay', 0.9, 8.0, 120, 250, 4, 2, '1000', 'IDR', 'Feed label HAY-01', '2026-12-23T00:00:00Z')")
    assert connection.execute("SELECT source_reference FROM farm_feed_ingredient_profiles WHERE farm_id='farm-1' AND ingredient_id='hay'").fetchone()[0] == "Feed label HAY-01"
    expect_integrity_error(connection, "INSERT INTO farm_feed_ingredient_profiles (farm_id, ingredient_id, dry_matter_fraction, metabolizable_energy_mj_per_kg_dm, crude_protein_grams_per_kg_dm, crude_fiber_grams_per_kg_dm, calcium_grams_per_kg_dm, phosphorus_grams_per_kg_dm, cost_per_kg_as_fed_decimal, currency_code, source_reference, updated_at_utc) VALUES ('farm-1', 'bad-feed', 0, 8, 120, 250, 4, 2, '1000', 'IDR', 'missing dry matter', '2026-12-23T00:00:00Z')")
    connection.execute("INSERT INTO prototype_scene_buildings (building_id, farm_id, building_type, position_x, position_y, position_z, rotation_degrees, placed_hour, purchase_cost_decimal, currency_code, reference_code, is_starter, created_at_utc) VALUES ('prototype-barn-1', 'farm-1', 'barn', -12, 0, 8, 0, 0, '0', 'IDR', 'starter-barn-01', 1, '2026-12-23T00:00:00Z')")
    assert connection.execute("SELECT is_starter FROM prototype_scene_buildings WHERE building_id='prototype-barn-1'").fetchone()[0] == 1
    expect_integrity_error(connection, "INSERT INTO prototype_scene_buildings (building_id, farm_id, building_type, position_x, position_y, position_z, rotation_degrees, placed_hour, purchase_cost_decimal, currency_code, reference_code, is_starter, created_at_utc) VALUES ('prototype-barn-bad', 'farm-1', 'shed', 0, 0, 0, 0, 0, '0', 'IDR', 'bad-building', 0, '2026-12-23T00:00:00Z')")
    connection.execute("""INSERT INTO farm_staff_assignments
        (assignment_id, staff_id, farm_id, building_instance_id, species_code,
         task_code, assigned_hour, ended_hour, last_updated_hour)
        VALUES ('assignment-1', 'staff-1', 'farm-1', NULL, NULL,
                'management', 60, NULL, 60)""")
    connection.execute("""INSERT INTO farm_staff_assignments
        (assignment_id, staff_id, farm_id, building_instance_id, species_code,
         task_code, assigned_hour, ended_hour, last_updated_hour)
        VALUES ('assignment-2', 'staff-2', 'farm-1', 'building-1', 'cattle',
                'animal_care', 60, NULL, 60)""")
    expect_integrity_error(connection, """INSERT INTO farm_staff_assignments
        (assignment_id, staff_id, farm_id, task_code, assigned_hour, ended_hour, last_updated_hour)
        VALUES ('assignment-duplicate', 'staff-2', 'farm-1', 'feeding', 61, NULL, 61)""")
    expect_integrity_error(connection, """INSERT INTO farm_staff_assignments
        (assignment_id, staff_id, farm_id, task_code, species_code, assigned_hour, ended_hour, last_updated_hour)
        VALUES ('assignment-nonplayable', 'staff-1', 'farm-1', 'animal_care', 'bees', 61, NULL, 61)""")
    expect_integrity_error(connection, """UPDATE farm_staff_members
        SET is_active=0, last_updated_hour=60 WHERE staff_id='staff-1'""")
    expect_integrity_error(connection, """UPDATE farm_staff_assignments
        SET ended_hour=60, last_updated_hour=60 WHERE assignment_id='assignment-2'""")
    connection.execute("""UPDATE farm_staff_assignments
        SET ended_hour=70, last_updated_hour=70 WHERE assignment_id='assignment-2'""")
    assert connection.execute("SELECT COUNT(*) FROM farm_staff_assignment_history WHERE assignment_id='assignment-2'").fetchone()[0] == 2
    expect_integrity_error(connection, """UPDATE farm_staff_assignment_history
        SET event_type=1 WHERE assignment_id='assignment-2' AND simulation_hour=60""")
    connection.execute("""INSERT INTO animal_feed_consumption_events
        (feeding_event_id, farm_id, animal_id, simulation_hour, total_quantity_kg_as_fed,
         total_cost_decimal, currency_code, reference_code, recorded_at_utc)
        VALUES ('feed-event-1', 'farm-1', 'animal-1', 80, 2.5, '125', 'IDR',
                'feed-reference-1', '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO animal_feed_consumption_lines
        (feeding_event_id, line_number, ingredient_id, quantity_kg_as_fed,
         dry_matter_fraction, crude_protein_grams_per_kg_dm, metabolizable_energy_mj_per_kg_dm, cost_per_kg_as_fed_decimal)
        VALUES ('feed-event-1', 0, 'hay', 2.5, 0.9, 8, 10, '50')""")
    assert connection.execute("SELECT COUNT(*) FROM animal_feed_consumption_lines WHERE feeding_event_id='feed-event-1'").fetchone()[0] == 1
    expect_integrity_error(connection, """INSERT INTO animal_feed_consumption_events
        (feeding_event_id, farm_id, animal_id, simulation_hour, total_quantity_kg_as_fed,
         total_cost_decimal, currency_code, reference_code, recorded_at_utc)
        VALUES ('feed-event-2', 'farm-1', 'animal-1', 81, 1, '50', 'IDR',
                'feed-reference-1', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """UPDATE animal_feed_consumption_events
        SET total_quantity_kg_as_fed=3 WHERE feeding_event_id='feed-event-1'""")
    expect_integrity_error(connection, """DELETE FROM animal_feed_consumption_lines
        WHERE feeding_event_id='feed-event-1'""")
    connection.execute("""INSERT INTO animal_feed_disappearance_events
        (disappearance_event_id, farm_id, animal_id, simulation_hour,
         total_offered_kg_as_fed, total_refused_kg_as_fed, total_spilled_kg_as_fed,
         total_apparent_disappearance_kg_as_fed, total_apparent_dry_matter_disappearance_kg,
         total_crude_protein_disappeared_grams, total_metabolizable_energy_disappeared_mj,
         all_losses_measured, reference_code, recorded_at_utc)
        VALUES ('disappearance-1', 'farm-1', 'animal-1', 90, 2.0, 0.4, 0.1,
                1.5, 1.35, 135, 10.8, 1, 'disappearance-ref-1', '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO animal_feed_disappearance_lines
        (disappearance_event_id, line_number, ingredient_id, offered_kg_as_fed,
         refused_kg_as_fed, spilled_kg_as_fed, apparent_disappearance_kg_as_fed,
         apparent_dry_matter_disappearance_kg, crude_protein_disappeared_grams,
         metabolizable_energy_disappeared_mj, all_losses_measured)
        VALUES ('disappearance-1', 0, 'hay', 2.0, 0.4, 0.1, 1.5, 1.35, 135, 10.8, 1)""")
    assert connection.execute("SELECT COUNT(*) FROM animal_feed_disappearance_lines WHERE disappearance_event_id='disappearance-1'").fetchone()[0] == 1
    expect_integrity_error(connection, """INSERT INTO animal_feed_disappearance_events
        (disappearance_event_id, farm_id, animal_id, simulation_hour,
         total_offered_kg_as_fed, total_refused_kg_as_fed, total_spilled_kg_as_fed,
         total_apparent_disappearance_kg_as_fed, total_apparent_dry_matter_disappearance_kg,
         total_crude_protein_disappeared_grams, total_metabolizable_energy_disappeared_mj,
         all_losses_measured, reference_code, recorded_at_utc)
        VALUES ('disappearance-2', 'farm-1', 'animal-1', 91, 1, 0, 0, 1, 0.9, 90, 7.2, 1,
                'disappearance-ref-1', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """UPDATE animal_feed_disappearance_events
        SET total_apparent_disappearance_kg_as_fed=2 WHERE disappearance_event_id='disappearance-1'""")
    expect_integrity_error(connection, """DELETE FROM animal_feed_disappearance_lines
        WHERE disappearance_event_id='disappearance-1'""")
    connection.execute("""INSERT INTO animal_treatment_events
        (treatment_id, farm_id, animal_id, simulation_hour, treatment_code, description,
         medication_or_service, provider, cost, currency_code, outcome_code, notes, recorded_at_utc)
        VALUES ('treatment-1', 'farm-1', 'animal-1', 100, 'vet-consult',
                'Veterinary examination', 'Clinical examination', 'Local veterinarian',
                '175000', 'IDR', 'follow-up', 'Recheck', '2026-12-23T00:00:00Z')""")
    assert connection.execute("SELECT cost FROM animal_treatment_events WHERE treatment_id='treatment-1'").fetchone()[0] == '175000'
    expect_integrity_error(connection, """INSERT INTO animal_treatment_events
        (treatment_id, farm_id, animal_id, simulation_hour, treatment_code, description,
         cost, currency_code, recorded_at_utc)
        VALUES ('treatment-wrong-farm', 'farm-other', 'animal-1', 101, 'visit',
                'Wrong farm', '1000', 'IDR', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """UPDATE animal_treatment_events
        SET cost='0' WHERE treatment_id='treatment-1'""")
    expect_integrity_error(connection, """DELETE FROM animal_treatment_events
        WHERE treatment_id='treatment-1'""")
    connection.executescript((ROOT / "database" / "migrations" / "0020_staff_task_work.sql").read_text(encoding="utf-8"))
    connection.execute("INSERT INTO farm_staff_task_work (assignment_id, feeding_event_id, simulation_hour, task_code, work_units, hours_used) VALUES ('assignment-1', 'feed-event-1', 80, 'feeding', 1, 0.8)")
    assert connection.execute("SELECT COUNT(*) FROM farm_staff_task_work WHERE assignment_id='assignment-1'").fetchone()[0] == 1
    expect_integrity_error(connection, "UPDATE farm_staff_task_work SET hours_used=0.1 WHERE feeding_event_id='feed-event-1'")
    expect_integrity_error(connection, "DELETE FROM farm_staff_task_work WHERE feeding_event_id='feed-event-1'")

    connection.executescript((ROOT / "database" / "migrations" / "0021_horse_training_sessions.sql").read_text(encoding="utf-8"))
    connection.execute("""INSERT INTO horse_training_sessions
        (record_id, farm_id, horse_id, started_hour, ended_hour, discipline, intensity,
         duration_minutes, distance_km, average_heart_rate_bpm, trainer_staff_id, notes, recorded_at_utc)
        VALUES ('training-1', 'farm-1', 'horse-1', 1, 2, 1, 1, 60, 3.2, 124, NULL,
                'Flatwork', '2026-12-23T00:00:00Z')""")
    assert connection.execute("SELECT duration_minutes, distance_km FROM horse_training_sessions WHERE record_id='training-1'").fetchone() == (60.0, 3.2)
    expect_integrity_error(connection, """INSERT INTO horse_training_sessions
        (record_id, farm_id, horse_id, started_hour, ended_hour, discipline, intensity,
         duration_minutes, recorded_at_utc)
        VALUES ('training-wrong-farm', 'farm-other', 'horse-1', 1, 2, 1, 1, 60,
                '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO horse_training_sessions
        (record_id, farm_id, horse_id, started_hour, ended_hour, discipline, intensity,
         duration_minutes, recorded_at_utc)
        VALUES ('training-non-horse', 'farm-1', 'animal-1', 1, 2, 1, 1, 60,
                '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO farm_staff_members
        (staff_id, farm_id, display_name, role_code, skill_level, daily_wage_decimal,
         hired_hour, is_active, last_paid_hour, last_updated_hour, created_at_utc)
        VALUES ('trainer-other', 'farm-other', 'Other Trainer', 'trainer', 80,
                '100000', 0, 1, NULL, 0, '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO horse_training_sessions
        (record_id, farm_id, horse_id, started_hour, ended_hour, discipline, intensity,
         duration_minutes, trainer_staff_id, recorded_at_utc)
        VALUES ('training-wrong-trainer', 'farm-1', 'horse-1', 1, 2, 1, 1, 60,
                'trainer-other', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, "UPDATE horse_training_sessions SET intensity=2 WHERE record_id='training-1'")
    expect_integrity_error(connection, "DELETE FROM horse_training_sessions WHERE record_id='training-1'")

    connection.executescript((ROOT / "database" / "migrations" / "0022_horse_training_staff_work.sql").read_text(encoding="utf-8"))
    connection.execute("""INSERT INTO farm_staff_assignments
        (assignment_id, staff_id, farm_id, building_instance_id, species_code,
         task_code, assigned_hour, ended_hour, last_updated_hour)
        VALUES ('horse-training-assignment', 'staff-3', 'farm-1', NULL, 'horse',
                'horse_training', 80, NULL, 80)""")
    connection.execute("""INSERT INTO horse_training_sessions
        (record_id, farm_id, horse_id, started_hour, ended_hour, discipline, intensity,
         duration_minutes, trainer_staff_id, recorded_at_utc)
        VALUES ('training-staff-legacy', 'farm-1', 'horse-1', 81, 82, 1, 1, 60,
                'staff-3', '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO horse_training_staff_work
        (assignment_id, training_record_id, simulation_hour, task_code, work_units, hours_used)
        VALUES ('horse-training-assignment', 'training-staff-legacy', 82, 'horse_training', 60, 1)""")

    connection.executescript((ROOT / "database" / "migrations" / "0023_horse_training_staff_skill_audit.sql").read_text(encoding="utf-8"))
    connection.executescript((ROOT / "database" / "migrations" / "0024_horse_training_staff_capacity.sql").read_text(encoding="utf-8"))
    assert connection.execute("""SELECT staff_skill_level, efficiency_multiplier, base_work_units_per_hour
        FROM horse_training_staff_work WHERE training_record_id='training-staff-legacy'""").fetchone() == (None, None, None)

    connection.execute("""INSERT INTO horse_training_sessions
        (record_id, farm_id, horse_id, started_hour, ended_hour, discipline, intensity,
         duration_minutes, trainer_staff_id, recorded_at_utc)
        VALUES ('training-staff-1', 'farm-1', 'horse-1', 83, 84, 1, 1, 60,
                'staff-3', '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO horse_training_staff_work
        (assignment_id, training_record_id, simulation_hour, task_code, staff_skill_level,
         efficiency_multiplier, base_work_units_per_hour, work_units, hours_used)
        VALUES ('horse-training-assignment', 'training-staff-1', 84, 'horse_training',
                55, 1.025, 60, 61.5, 1)""")
    assert connection.execute("SELECT staff_skill_level, efficiency_multiplier, base_work_units_per_hour, work_units, hours_used FROM horse_training_staff_work WHERE training_record_id='training-staff-1'").fetchone() == (55.0, 1.025, 60.0, 61.5, 1.0)
    expect_integrity_error(connection, """INSERT INTO horse_training_staff_work
        (assignment_id, training_record_id, simulation_hour, task_code, staff_skill_level,
         efficiency_multiplier, base_work_units_per_hour, work_units, hours_used)
        VALUES ('assignment-1', 'training-staff-1', 84, 'horse_training', 55, 1.025, 60, 61.5, 1)""")
    connection.execute("""INSERT INTO horse_training_sessions
        (record_id, farm_id, horse_id, started_hour, ended_hour, discipline, intensity,
         duration_minutes, trainer_staff_id, recorded_at_utc)
        VALUES ('training-staff-overlap', 'farm-1', 'horse-1', 83, 84, 2, 2, 60,
                'staff-3', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO horse_training_staff_work
        (assignment_id, training_record_id, simulation_hour, task_code, staff_skill_level,
         efficiency_multiplier, base_work_units_per_hour, work_units, hours_used)
        VALUES ('horse-training-assignment', 'training-staff-overlap', 84, 'horse_training',
                80, 1.15, 60, 69, 1)""")
    expect_integrity_error(connection, "UPDATE horse_training_staff_work SET hours_used=0.5 WHERE training_record_id='training-staff-1'")
    expect_integrity_error(connection, "DELETE FROM horse_training_staff_work WHERE training_record_id='training-staff-1'")
    

    connection.executescript((ROOT / "database" / "migrations" / "0025_horse_training_recovery_observations.sql").read_text(encoding="utf-8"))
    connection.execute("""INSERT INTO horse_training_recovery_observations
        (observation_id, farm_id, horse_id, training_record_id, minutes_after_end,
         heart_rate_bpm, respiration_rate_bpm, protocol_code, environment_notes, recorded_at_utc)
        VALUES ('recovery-1', 'farm-1', 'horse-1', 'training-staff-1', 5,
                96, 18, 'standard_1_5_15', 'indoor arena; same footing', '2026-12-23T00:00:00Z')""")
    assert connection.execute("""SELECT heart_rate_bpm, respiration_rate_bpm
        FROM horse_training_recovery_observations WHERE observation_id='recovery-1'""").fetchone() == (96.0, 18.0)
    expect_integrity_error(connection, """INSERT INTO horse_training_recovery_observations
        (observation_id, farm_id, horse_id, training_record_id, minutes_after_end,
         heart_rate_bpm, respiration_rate_bpm, protocol_code, recorded_at_utc)
        VALUES ('recovery-duplicate', 'farm-1', 'horse-1', 'training-staff-1', 5,
                100, NULL, 'standard_1_5_15', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO horse_training_recovery_observations
        (observation_id, farm_id, horse_id, training_record_id, minutes_after_end,
         heart_rate_bpm, respiration_rate_bpm, protocol_code, recorded_at_utc)
        VALUES ('recovery-mismatch', 'farm-1', 'horse-2', 'training-staff-1', 10,
                80, NULL, 'standard_1_5_15', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, "UPDATE horse_training_recovery_observations SET heart_rate_bpm=90 WHERE observation_id='recovery-1'")
    expect_integrity_error(connection, "DELETE FROM horse_training_recovery_observations WHERE observation_id='recovery-1'")

    connection.executescript((ROOT / "database" / "migrations" / "0026_avian_egg_clutch_lifecycle.sql").read_text(encoding="utf-8"))
    connection.executescript((ROOT / "database" / "migrations" / "0027_avian_laying_schedule_history.sql").read_text(encoding="utf-8"))
    connection.executescript((ROOT / "database" / "migrations" / "0028_avian_mating_history.sql").read_text(encoding="utf-8"))
    connection.execute("""INSERT INTO avian_mating_records
        (mating_id, farm_id, dam_id, sire_id, species_code, mated_hour, recorded_at_utc)
        VALUES ('mating-1', 'farm-1', 'chicken-parent', 'chicken-rooster', 'chicken', 500,
                '2026-12-23T00:00:00Z')""")
    assert connection.execute("SELECT dam_id, sire_id FROM avian_mating_records WHERE mating_id='mating-1'").fetchone() == ("chicken-parent", "chicken-rooster")
    expect_integrity_error(connection, """INSERT INTO avian_mating_records
        (mating_id, farm_id, dam_id, sire_id, species_code, mated_hour, recorded_at_utc)
        VALUES ('mating-wrong-farm', 'farm-2', 'chicken-parent', 'chicken-rooster', 'chicken', 501,
                '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, "UPDATE avian_mating_records SET mated_hour=501 WHERE mating_id='mating-1'")
    expect_integrity_error(connection, "DELETE FROM avian_mating_records WHERE mating_id='mating-1'")
    connection.execute("""INSERT INTO avian_egg_clutches
        (clutch_id, farm_id, dam_id, species_code, started_hour, created_at_utc)
        VALUES ('clutch-1', 'farm-1', 'chicken-parent', 'chicken', 10, '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO avian_laying_schedules
        (farm_id, dam_id, species_code, next_lay_hour, eggs_laid, attempts_skipped,
         created_at_utc, updated_at_utc)
        VALUES ('farm-1', 'chicken-parent', 'chicken', 600, 0, 0,
                '2026-12-23T00:00:00Z', '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO avian_eggs
        (egg_id, farm_id, clutch_id, dam_id, species_code, laid_hour, status_code,
         last_event_hour, created_at_utc, updated_at_utc)
        VALUES ('egg-laying-schedule', 'farm-1', 'clutch-1', 'chicken-parent',
                'chicken', 600, 0, 600, '2026-12-23T00:00:00Z', '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO avian_laying_attempts
        (attempt_id, farm_id, dam_id, species_code, scheduled_hour, interval_hours,
         laid, egg_id, recorded_at_utc)
        VALUES ('lay-attempt-1', 'farm-1', 'chicken-parent', 'chicken', 600, 24,
                1, 'egg-laying-schedule', '2026-12-23T00:00:00Z')""")
    connection.execute("""UPDATE avian_laying_schedules SET next_lay_hour=624,
        last_attempt_hour=600, eggs_laid=1, updated_at_utc='2026-12-23T00:00:00Z'
        WHERE farm_id='farm-1' AND dam_id='chicken-parent'""")
    assert connection.execute("SELECT next_lay_hour, eggs_laid FROM avian_laying_schedules WHERE dam_id='chicken-parent'").fetchone() == (624, 1)
    expect_integrity_error(connection, """INSERT INTO avian_laying_attempts
        (attempt_id, farm_id, dam_id, species_code, scheduled_hour, interval_hours,
         laid, egg_id, recorded_at_utc)
        VALUES ('lay-attempt-out-of-order', 'farm-1', 'chicken-parent', 'chicken',
                700, 24, 0, NULL, '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, "UPDATE avian_laying_attempts SET laid=0 WHERE attempt_id='lay-attempt-1'")
    expect_integrity_error(connection, "DELETE FROM avian_laying_attempts WHERE attempt_id='lay-attempt-1'")
    expect_integrity_error(connection, "DELETE FROM avian_laying_schedules WHERE dam_id='chicken-parent'")
    connection.execute("""INSERT INTO avian_eggs
        (egg_id, farm_id, clutch_id, dam_id, species_code, laid_hour, status_code,
         last_event_hour, created_at_utc, updated_at_utc)
        VALUES ('egg-hatched', 'farm-1', 'clutch-1', 'chicken-parent', 'chicken', 20, 0,
                20, '2026-12-23T00:00:00Z', '2026-12-23T00:00:00Z')""")
    connection.execute("""UPDATE avian_eggs SET sire_id='chicken-rooster', status_code=1,
        last_event_hour=21, updated_at_utc='2026-12-23T00:00:00Z' WHERE egg_id='egg-hatched'""")
    connection.execute("""UPDATE avian_eggs SET status_code=3, incubation_started_hour=22,
        due_hour=526, last_event_hour=22, updated_at_utc='2026-12-23T00:00:00Z'
        WHERE egg_id='egg-hatched'""")
    connection.execute("""UPDATE avian_eggs SET last_candled_hour=100,
        last_embryo_viability=1, last_event_hour=100, updated_at_utc='2026-12-23T00:00:00Z'
        WHERE egg_id='egg-hatched'""")
    connection.execute("""UPDATE avian_eggs SET status_code=4, hatchling_id='chicken-hatchling',
        outcome_reason='Hatched', last_event_hour=526, updated_at_utc='2026-12-23T00:00:00Z'
        WHERE egg_id='egg-hatched'""")
    connection.execute("""INSERT INTO avian_eggs
        (egg_id, farm_id, clutch_id, dam_id, species_code, laid_hour, status_code,
         last_event_hour, created_at_utc, updated_at_utc)
        VALUES ('egg-infertile', 'farm-1', 'clutch-1', 'chicken-parent', 'chicken', 21, 0,
                21, '2026-12-23T00:00:00Z', '2026-12-23T00:00:00Z')""")
    connection.execute("""UPDATE avian_eggs SET status_code=2, outcome_reason='No viable sperm',
        last_event_hour=22, updated_at_utc='2026-12-23T00:00:00Z' WHERE egg_id='egg-infertile'""")
    assert connection.execute("SELECT status_code FROM avian_eggs WHERE egg_id='egg-hatched'").fetchone()[0] == 4
    assert connection.execute("SELECT status_code FROM avian_eggs WHERE egg_id='egg-infertile'").fetchone()[0] == 2
    assert [row[0] for row in connection.execute(
        "SELECT event_code FROM avian_egg_events WHERE egg_id='egg-hatched' ORDER BY rowid"
    )] == ['laid', 'fertilized', 'incubation_started', 'candled', 'hatched']
    expect_integrity_error(connection, """INSERT INTO avian_egg_clutches
        (clutch_id, farm_id, dam_id, species_code, started_hour, created_at_utc)
        VALUES ('bad-clutch-farm', 'farm-2', 'chicken-parent', 'chicken', 10, '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO avian_eggs
        (egg_id, farm_id, clutch_id, dam_id, species_code, laid_hour, status_code,
         last_event_hour, created_at_utc, updated_at_utc)
        VALUES ('bad-egg-dam', 'farm-1', 'clutch-1', 'chicken-rooster', 'chicken', 23, 0,
                23, '2026-12-23T00:00:00Z', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, "UPDATE avian_egg_events SET event_code='changed' WHERE egg_id='egg-hatched'")
    expect_integrity_error(connection, "DELETE FROM avian_egg_events WHERE egg_id='egg-hatched'")
    expect_integrity_error(connection, "DELETE FROM avian_eggs WHERE egg_id='egg-hatched'")
    expect_integrity_error(connection, "UPDATE avian_egg_clutches SET started_hour=11 WHERE clutch_id='clutch-1'")
    expect_integrity_error(connection, "DELETE FROM avian_egg_clutches WHERE clutch_id='clutch-1'")

    connection.executescript((ROOT / "database" / "migrations" / "0029_mammalian_reproductive_cycles.sql").read_text(encoding="utf-8"))
    connection.executescript((ROOT / "database" / "migrations" / "0030_mammalian_breeding_policy_snapshots.sql").read_text(encoding="utf-8"))
    connection.executescript((ROOT / "database" / "migrations" / "0031_cattle_neonatal_records.sql").read_text(encoding="utf-8"))
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
        VALUES ('cattle-dam', 'cattle', 'bali', 'farm-1', 1, 0, '2026-12-23T00:00:00Z')""")
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
        VALUES ('cattle-sire', 'cattle', 'bali', 'farm-1', 2, 0, '2026-12-23T00:00:00Z')""")
    connection.execute("INSERT INTO animal_current_ownership (animal_id, farm_id) VALUES ('cattle-dam', 'farm-1')")
    connection.execute("INSERT INTO animal_current_ownership (animal_id, farm_id) VALUES ('cattle-sire', 'farm-1')")
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, birth_time_known, created_at_utc)
        VALUES ('cattle-dam-unknown', 'cattle', 'bali', 'farm-1', 1, 0, 0, '2026-12-23T00:00:00Z')""")
    connection.execute("INSERT INTO animal_current_ownership (animal_id, farm_id) VALUES ('cattle-dam-unknown', 'farm-1')")
    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
        VALUES ('cattle-dam-2', 'cattle', 'bali', 'farm-1', 1, 0, '2026-12-23T00:00:00Z')""")
    connection.execute("INSERT INTO animal_current_ownership (animal_id, farm_id) VALUES ('cattle-dam-2', 'farm-1')")
    connection.execute("""INSERT INTO mammalian_reproductive_cycles
        (cycle_id, farm_id, dam_id, sire_id, species_code, cycle_type, started_hour,
         due_hour, expected_offspring_min, expected_offspring_max, recovery_hours,
         status, created_at_utc)
        VALUES ('gestation-1', 'farm-1', 'cattle-dam', 'cattle-sire', 'cattle', 1,
                100, 6892, 1, 1, 1080, 1, '2026-12-23T00:00:00Z')""")
    assert connection.execute("""SELECT status, due_hour, recovery_hours
        FROM mammalian_reproductive_cycles WHERE cycle_id='gestation-1'""").fetchone() == (1, 6892, 1080)
    assert connection.execute("""SELECT policy_snapshot_status,
        minimum_female_age_hours, maximum_relationship_coefficient
        FROM mammalian_reproductive_cycles WHERE cycle_id='gestation-1'""").fetchone() == (
            'legacy_unrecorded', None, None)
    expect_integrity_error(connection, """INSERT INTO mammalian_reproductive_cycles
        (cycle_id, farm_id, dam_id, sire_id, species_code, cycle_type, started_hour,
         due_hour, expected_offspring_min, expected_offspring_max, recovery_hours,
         status, created_at_utc)
        VALUES ('gestation-duplicate', 'farm-1', 'cattle-dam', 'cattle-sire', 'cattle', 1,
                101, 6893, 1, 1, 1080, 1, '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO mammalian_reproductive_cycles
        (cycle_id, farm_id, dam_id, sire_id, species_code, cycle_type, started_hour,
         due_hour, expected_offspring_min, expected_offspring_max, recovery_hours,
         status, created_at_utc)
        VALUES ('gestation-bird', 'farm-1', 'chicken-parent', 'chicken-rooster', 'chicken', 1,
                100, 604, 1, 1, 0, 1, '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, "UPDATE mammalian_reproductive_cycles SET due_hour=6893 WHERE cycle_id='gestation-1'")
    expect_integrity_error(connection, """INSERT INTO mammalian_reproductive_cycles
        (cycle_id, farm_id, dam_id, sire_id, species_code, cycle_type, started_hour,
         due_hour, expected_offspring_min, expected_offspring_max, recovery_hours,
         status, created_at_utc)
        VALUES ('gestation-unknown-birth', 'farm-1', 'cattle-dam-unknown', 'cattle-sire',
                'cattle', 1, 100, 6892, 1, 1, 1080, 1, '2026-12-23T00:00:00Z')""")
    connection.execute("""UPDATE mammalian_reproductive_cycles
        SET status=2, outcome_reason='completed:1', ended_hour=6892,
            next_eligible_hour=7972 WHERE cycle_id='gestation-1'""")
    assert connection.execute("""SELECT status, next_eligible_hour
        FROM mammalian_reproductive_cycles WHERE cycle_id='gestation-1'""").fetchone() == (2, 7972)
    connection.execute("""INSERT INTO mammalian_reproductive_cycles
        (cycle_id, farm_id, dam_id, sire_id, species_code, cycle_type, started_hour,
         due_hour, expected_offspring_min, expected_offspring_max, recovery_hours,
         status, created_at_utc, minimum_female_age_hours, minimum_male_age_hours,
         maximum_female_age_hours, maximum_male_age_hours, minimum_health_score,
         maximum_relationship_coefficient, policy_snapshot_status)
        VALUES ('gestation-policy', 'farm-1', 'cattle-dam', 'cattle-sire', 'cattle', 1,
                7000, 13792, 1, 1, 1080, 1, '2026-12-23T00:00:00Z',
                3000, 2400, 9000, 8000, 65, 0.125, 'captured')""")
    assert connection.execute("""SELECT minimum_female_age_hours, minimum_male_age_hours,
        maximum_female_age_hours, maximum_male_age_hours, minimum_health_score,
        maximum_relationship_coefficient, policy_snapshot_status
        FROM mammalian_reproductive_cycles WHERE cycle_id='gestation-policy'""").fetchone() == (
            3000, 2400, 9000, 8000, 65.0, 0.125, 'captured')
    expect_integrity_error(connection, """UPDATE mammalian_reproductive_cycles
        SET minimum_health_score=80 WHERE cycle_id='gestation-policy'""")
    expect_integrity_error(connection, """UPDATE mammalian_reproductive_cycles
        SET policy_snapshot_status='legacy_unrecorded' WHERE cycle_id='gestation-policy'""")
    expect_integrity_error(connection, """INSERT INTO mammalian_reproductive_cycles
        (cycle_id, farm_id, dam_id, sire_id, species_code, cycle_type, started_hour,
         due_hour, expected_offspring_min, expected_offspring_max, recovery_hours,
         status, created_at_utc, minimum_female_age_hours, minimum_male_age_hours,
         maximum_female_age_hours, maximum_male_age_hours, minimum_health_score,
         maximum_relationship_coefficient, policy_snapshot_status)
        VALUES ('gestation-policy-age-invalid', 'farm-1', 'cattle-dam-2', 'cattle-sire',
                'cattle', 1, 7000, 13792, 1, 1, 1080, 1, '2026-12-23T00:00:00Z',
                8000, 2400, 9000, 8000, 65, 0.125, 'captured')""")
    expect_integrity_error(connection, "UPDATE mammalian_reproductive_cycles SET status=3 WHERE cycle_id='gestation-1'")
    expect_integrity_error(connection, "UPDATE mammalian_reproductive_cycles SET outcome_reason='tampered' WHERE cycle_id='gestation-1'")
    expect_integrity_error(connection, "DELETE FROM mammalian_reproductive_cycles WHERE cycle_id='gestation-1'")

    connection.execute("""INSERT INTO animals
        (animal_id, species_code, breed_id, farm_id, sex, birth_hour, dam_id, sire_id,
         birth_time_known, created_at_utc)
        VALUES ('calf-neonatal-1', 'cattle', 'bali', 'farm-1', 2, 6892,
                'cattle-dam', 'cattle-sire', 1, '2026-12-23T00:00:00Z')""")
    connection.execute("INSERT INTO animal_current_ownership (animal_id, farm_id) VALUES ('calf-neonatal-1', 'farm-1')")
    connection.execute("""INSERT INTO cattle_neonatal_records
        (calf_id, farm_id, birth_hour, recorded_hour, birth_weight_kg,
         vigor_observation_code, calving_assistance_code, first_standing_hour,
         first_colostrum_hour, colostrum_volume_ml, colostrum_brix_percent,
         notes, created_at_utc)
        VALUES ('calf-neonatal-1', 'farm-1', 6892, 6893, 32.5,
                'alert', 'none_reported', 6900, 6895, 2000, 24.5,
                'Observed at birth; no clinical conclusion inferred.',
                '2026-12-23T00:00:00Z')""")
    assert connection.execute("""SELECT birth_weight_kg, vigor_observation_code,
        first_standing_hour, first_colostrum_hour, colostrum_volume_ml,
        colostrum_brix_percent FROM cattle_neonatal_records
        WHERE calf_id='calf-neonatal-1'""").fetchone() == (
            32.5, 'alert', 6900, 6895, 2000.0, 24.5)
    expect_integrity_error(connection, """UPDATE cattle_neonatal_records
        SET birth_weight_kg=99 WHERE calf_id='calf-neonatal-1'""")
    expect_integrity_error(connection, "DELETE FROM cattle_neonatal_records WHERE calf_id='calf-neonatal-1'")
    expect_integrity_error(connection, """INSERT INTO cattle_neonatal_records
        (calf_id, farm_id, birth_hour, recorded_hour, vigor_observation_code,
         calving_assistance_code, created_at_utc)
        VALUES ('chicken-parent', 'farm-1', 0, 1, 'not_assessed',
                'unknown', '2026-12-23T00:00:00Z')""")
    expect_integrity_error(connection, """INSERT INTO cattle_neonatal_records
        (calf_id, farm_id, birth_hour, recorded_hour, vigor_observation_code,
         calving_assistance_code, created_at_utc)
        VALUES ('calf-neonatal-1', 'farm-1', 6892, 6891, 'not_assessed',
                'unknown', '2026-12-23T00:00:00Z')""")

    assert connection.execute("PRAGMA foreign_key_check").fetchall() == []
    print("SQLite schema validation passed: seven species, lineage/FKs, feed, finance, production lots/sales, health, genetics, horse career and training history, blueprints/buildings, ownership, staff payroll, assignments, immutable individual feeding history, measured feed-disappearance history, individual animal treatment-cost history, explicit unknown birth-time state, sourced farm feed ingredient profiles, prototype scene building placements, immutable horse-training staff work with historical skill audit, append-only horse recovery observations, immutable avian egg clutch lifecycle events, and per-bird laying schedule/attempt history, immutable avian mating exposure history, durable mammalian gestation, immutable breeding eligibility policy snapshots, postpartum recovery history, and append-only measured cattle neonatal observations.")
    connection.close()

if __name__ == "__main__":
    main()
