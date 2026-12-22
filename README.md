# Livestock Dynasty

A realistic livestock management and breeding simulation focused on seven playable species: cattle, chicken, goat, sheep, pig, domestic duck, and horse.

## Project status

This repository is the source foundation, not yet a playable Unity game. The first commit establishes domain contracts and a starter architecture. Unity scene setup, runtime integration, SQLite execution, automated tests, and production animal assets are not yet verified.

## Technology direction

- Unity 6 LTS
- C# domain/application code
- URP for rendering
- SQLite for single-player persistence
- PostgreSQL as a future server option
- Blender for 3D production

## Repository layout

- `src/LD.Core/` — simulation time, IDs, animal identity, domain events
- `src/LD.Species/` — species module contracts and seven species codes
- `database/migrations/` — initial SQLite schema draft
- `docs/` — architecture and implementation status

## Core rules

1. Every animal has a permanent unique ID.
2. Species-specific biology belongs in species modules; do not reuse cattle biology for other species.
3. Genotype, phenotype, and current condition are separate concepts.
4. Simulation time is measured in integer hours.
5. Important domain events are append-only and versioned.
6. Money uses decimal precision; financial balances must be ledger-derived.
7. Never silently rewrite confirmed parentage or historical events.

## Next implementation milestones

1. Unity project bootstrap and assembly definitions.
2. Animal repository and event store implementations.
3. Deterministic world clock and event scheduler.
4. Genetics and breeding engine.
5. Growth, nutrition, health, and reproduction.
6. Cattle + chicken vertical slice.
7. Flexible construction, production, and economy.
8. Remaining five species, horse racing, and production visuals.

See [docs/PROJECT_STATUS.md](docs/PROJECT_STATUS.md) before treating any subsystem as implemented.
