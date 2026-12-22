# Livestock Dynasty

A realistic livestock management, breeding, and farm-economy simulation focused on seven playable species: cattle, chicken, goat, sheep, pig, domestic duck, and horse.

## Verified repository snapshot

- Latest verified GitHub Actions run: **#388** (22 December 2026).
- Release build: passed with 0 warnings and 0 errors.
- Automated tests: **212 passed, 0 failed, 0 skipped**.
- This repository currently contains the C# simulation/domain foundation and automated tests. It is **not yet a playable Unity game**.

## Implemented foundations

- Permanent individual animal identity, lifecycle, simulation clock, event journal coordination, and species registry.
- SQLite persistence adapters for animal identity/lineage, append-only aggregate events, world-clock snapshots, atomic feed inventory, validated farm finance, traceable production, longitudinal health/condition observations, genotype/evaluation history, horse career results, customizable building blueprint libraries, placed building instances with maintenance history, current animal ownership/transfer history, atomic animal sale settlement, and staff contract/payroll persistence and task assignments that debits the buyer, credits the seller, and transfers ownership in one database transaction. SQLite online backup/restore validates integrity and foreign keys; named save slots support safe identifiers, metadata, atomic file replacement, listing, restoring, and deletion. Traceable production lots can be sold with stock and farm cash updated atomically. A transactional migration runner tracks SHA-256 checksums and rejects edits to applied migrations. The persistence project targets net8.0 and netstandard2.1; staff daily payroll is persisted as finance-linked, all-or-nothing transactions, and staff task assignments can be linked to playable species and operational buildings. Evidence-graded growth references now cover all seven playable species; see docs/biology/GROWTH_REFERENCE_COVERAGE.md for population scope and source provenance. A Unity 6 scaffold is available in the UnityProject folder with shared Core/Species local packages and a generated 3D farm blockout scene; Unity Editor compilation and a player build are still pending.
- Genetics, deterministic inheritance foundation, pedigree analysis, and breeding eligibility.
- Species-specific starter biology profiles and a sourced starter breed catalogue covering all seven species (48 initial breed/line entries).
- Breed visual descriptor catalogue with 18 evidence-backed phenotype profiles; missing evidence is not fabricated.
- Mammalian birth/offspring identity and genotype inheritance workflow.
- Individual avian egg lifecycle, laying/fertilization, incubation profiles, hatchery batches, telemetry assessment, embryo inspection, and hatchling identity/genotype foundations.
- Growth, feed/ration primitives, health observations/cases/interventions, and individual production traceability.
- Cattle beef/dairy starter profiles, measured milk recording, poultry broiler readiness, pig litter management, and small-ruminant production records.
- Farm cash ledger, animal valuation based on observed market quotes, animal sale/ownership transfer, and measured meat processing.
- Flexible default-template, modified-template, and freeform housing construction with compliance checks and cost estimation.
- Horse genetics/readiness foundations, race ranking and prize settlement, and append-only career statistics.

These are bounded foundations, not proof that every species is complete. See the species matrix for the exact scope limits.

## Technology direction

- Target platform: PC
- Engine: Unity 6 LTS
- Rendering: URP
- Domain/application code: C#
- Persistence direction: SQLite for single-player; PostgreSQL is a future server option
- 3D content: Blender

## Repository layout

- `src/LD.Core/` — domain identity, simulation time, finance, health, reproduction, genetics, feed, and event foundations
- `src/LD.Species/` — seven species profiles, breed/visual catalogues, construction, production, and horse racing
- `src/LD.Persistence/` — SQLite database initialization and persistence adapters
- `tests/LD.Core.Tests/` — automated domain tests
- `database/migrations/` — initial SQLite schema validated against an in-memory database in CI
- `docs/` — project status, roadmap, species completion matrix, and research notes

## Non-negotiable simulation rules

1. Every animal has a permanent unique ID.
2. Species-specific biology must not be copied from cattle to other species.
3. Genotype, phenotype, and current condition are separate concepts.
4. Simulation time is measured in integer hours.
5. Important domain events are append-only and versioned.
6. Money uses decimal precision; balances are ledger-derived.
7. Confirmed parentage and historical events must never be silently rewritten.
8. Every numeric biological default needs source, population/breed scope, evidence grade, and review status.
9. Unknown or unsupported data remains explicitly unknown; do not invent biological constants.

## Remaining release gates

1. Complete evidence-backed species biology, nutrition, welfare, veterinary, production, and economy independently for all seven species.
2. Finish operational farm economy: recurring costs, staff, machinery, logistics, storage, contracts, debt, and meaningful late-game money sinks.
3. Complete horse training progression, fatigue, injury/recovery, and breed-aware performance modelling.
4. Expand persistence to complete farm-state snapshots, additional versioned schema upgrades, backup/restore, and end-to-end save/load.
5. Bootstrap the Unity 6 project, scenes, UI, simulation loop, and PC input.
6. Integrate realistic seven-species models, breed variation, rigs, animations, and materials.
7. Run end-to-end gameplay, persistence, performance, and release tests.

A species is not marked DONE until its evidence, gameplay, tests, economy hooks, and Unity integration gates are satisfied.

See [docs/PROJECT_STATUS.md](docs/PROJECT_STATUS.md), [docs/SPECIES_COMPLETION_MATRIX.md](docs/SPECIES_COMPLETION_MATRIX.md), and [docs/DEVELOPMENT_ROADMAP.md](docs/DEVELOPMENT_ROADMAP.md).
