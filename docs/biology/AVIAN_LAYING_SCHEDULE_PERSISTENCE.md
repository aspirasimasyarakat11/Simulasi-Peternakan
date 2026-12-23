# Avian Laying Schedule Persistence

Last reviewed: 2026-12-23

## Scope

Migration 0027 persists one active laying clock per known-age female chicken or domestic duck, plus an immutable record of every scheduled laying opportunity. It complements migration 0026, which persists individual eggs and their lifecycle.

## Attempt accounting

Each due schedule entry is recorded as either:
- **Laid:** references exactly one newly persisted egg with the same dam, species, farm, and scheduled hour.
- **Skipped:** records that the scheduled opportunity was not eligible; it cannot reference an egg.

The attempt ledger is append-only. The schedule's next due time, last attempt, laid count, and skipped count advance in the same SQLite transaction as the attempt, any new egg, its animal production record, and the saleable egg inventory lot. If any insert, trigger, counter check, production-lot identity check, or egg identity check fails, the whole batch rolls back.

## Domain integration

`AvianLayingService.ProcessDue` returns the exact ordered attempt list, including skipped opportunities, not only the eggs produced and aggregate skipped count. `SqliteAvianLayingScheduleStore.PersistAttemptsWithClutchAsync` creates a new clutch and atomically persists its eggs, lifecycle events, attempts, animal production records, saleable inventory lot, and schedule counters. The store also restores the schedule counters and next due time from SQLite.

## Integrity constraints

- Schedule dam must be a known-age female chicken or domestic duck currently owned by the same farm.
- One schedule per dam; species and farm identity are immutable.
- Attempts must occur exactly at the schedule's current next due hour and in chronological order.
- Each attempt has a positive interval; the schedule advances by exactly that interval.
- Laid attempts reference one new egg matching the dam, species, farm, and hour.
- Skipped attempts must not reference an egg.
- Schedule counters must agree with the appended attempt record.
- Attempt history and schedule identity cannot be deleted or rewritten.

## Limitations

- This persists the laying clock and attempt audit. It does not generate a biological laying interval from breed, season, photoperiod, nutrition, or health; those remain explicit profile inputs.
- A Unity player-facing poultry/duck workbench now supports manual condition observations, schedule creation, due-attempt processing, persistent egg output, and sale into farm cash. The UI is still a prototype workbench; it is not final art or a full poultry management screen.
- This layer does not infer fertility, incubation success, or egg quality.

## Verification coverage

The persistence suite exercises one successful laying attempt followed by two skipped opportunities, validates exact counters and next due time, rejects wrong-farm schedule creation, proves rollback when an egg production record uses the wrong lot, checks immutable history, verifies saleable lot creation, and verifies backup/restore.
