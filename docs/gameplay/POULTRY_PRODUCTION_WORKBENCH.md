# Poultry Production Workbench (Unity Prototype)

Last reviewed: 2026-12-23

## Player workflow

1. Select a registered female chicken or domestic duck in the 3D farm.
2. Create a per-bird laying schedule. The schedule persists the next due hour and its cumulative laid/skipped counts.
3. Enter and save a condition observation before a scheduled attempt: live weight, body condition, health, hydration, and stress scores.
4. At or after a scheduled hour, process due attempts using the latest observation that is not later than the scheduled attempt and remains within the profile freshness window. Attempts missed before a later observation are recorded as skipped; the game does not infer past condition from future data.
5. Review egg lots and sell a chosen whole-egg quantity from the oldest available lot.
6. Continue to the Avian Hatchery Workbench to record fertility, incubation, candling, and hatching for each egg. Egg production records, lot inventory, sale stock decrement, and farm cash settlement use the existing SQLite production/economy systems.

The workbench does not invent sensor readings. Its condition fields are explicit player-entered assessments. Condition recording and laying processing are separate actions so an observation can be saved before the scheduled due hour.

## Starting prototype flock

For a fresh prototype database, the starter chicken and duck are registered as female with known birth time at simulation hour zero. The new-farm prototype clock starts at day 180 so the poultry vertical slice can be exercised immediately. This is a deliberate demo scenario, not a universal husbandry recommendation. Existing saved poultry records with unknown sex or unknown birth time are not silently rewritten; a new eligible starter identity is created for the scene actor instead.

## Profile assumptions

- Chicken first-lay age uses the backyard-hen reference of approximately 180 days from University of Minnesota Extension ([Raising chickens for eggs](https://extension.umn.edu/agriculture/animals-and-livestock/poultry/raising-chickens-for-eggs)). The same extension distinguishes commercial pullets at around 20 weeks from backyard hens at around six months. The laying interval defaults to 48 hours as a configurable farm setting; it is not a guaranteed per-hen rate.
- Duck planning age defaults to 172 days, rounded up from 24.53 weeks (171.71 days), the reported mean age at first egg for Mojosari ducks in an Indonesian Alabio/Mojosari genotype study (IOP Conference Series: Earth and Environmental Science 387, 012083, 2019; [DOI: 10.1088/1755-1315/387/1/012083](https://doi.org/10.1088/1755-1315/387/1/012083)). The same paper reports 24.27 weeks for Alabio and gives sample means/standard deviations; these are group averages, not individual minimum ages. Duck laying interval defaults to 36 hours as an adjustable planning assumption.
- Body-condition, health, hydration, and stress gates (BCS 2–4, other scores 60/60/50) are prototype gameplay thresholds, not veterinary standards or sourced diagnostic cutoffs.
- A laying attempt that predates the latest condition observation is recorded as skipped. The game never backdates a current condition score to claim the bird was healthy at a past due hour.

## Atomic persistence

The laying schedule store commits:
- each scheduled attempt (laid or skipped);
- the individual egg row and its initial lifecycle event;
- the schedule's next due time and counters;
- the corresponding animal production record and saleable egg inventory lot.

These writes share one SQLite transaction. A mismatched egg lot/production record or failed database constraint rolls the whole batch back. Egg fertility, incubation, candling, hatching, and failure are recorded separately through the egg lifecycle system.

The follow-on hatchery lifecycle and its limits are documented in [AVIAN_HATCHERY_WORKBENCH.md](AVIAN_HATCHERY_WORKBENCH.md).

## Verification boundaries

Automated CI verifies .NET builds/tests, Unity-compatible persistence build, SQLite constraints, and Unity scaffold wiring. This does not replace Unity Editor compilation, an actual scene playtest, visual QA, or a platform build.
