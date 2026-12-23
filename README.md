# Livestock Dynasty

A realistic livestock management, breeding, and farm-economy simulation focused on seven playable species: cattle, chicken, goat, sheep, pig, domestic duck, and horse.

## Verified repository snapshot

- Latest verified integration checks: [Astra persistence #51345193661](https://github.com/aspirasimasyarakat11/Simulasi-Peternakan/actions/runs/51345193661), [Unity care workbench #51345722491](https://github.com/aspirasimasyarakat11/Simulasi-Peternakan/actions/runs/51345722491), [cattle Blender build #51353618829](https://github.com/aspirasimasyarakat11/Simulasi-Peternakan/actions/runs/51353618829), and [cattle asset publisher #51353764699](https://github.com/aspirasimasyarakat11/Simulasi-Peternakan/actions/runs/51353764699), all successful on 23 December 2026.
- Release build, Unity-compatible persistence build, automated tests, SQLite schema validation, Unity scaffold static validation, actual Blender FBX generation, and automatic repository publication passed.
- Latest domain test suite: **497 passed, 0 failed, 0 skipped**.
- Latest verified test log: **497 passed, 0 failed, 0 skipped**.
- The repository contains 32 versioned SQLite migrations, including append-only Astra care assessment and observation provenance records.
- The repository contains a substantial C# domain/persistence foundation and an initial Unity 6 blockout scaffold. It is **not yet a verified playable Unity game**; Unity Editor compilation and a PC player build remain open.

## Implemented foundations

- Permanent individual animal identity, lifecycle, lineage, simulation clock, append-only event journal, and species/breed validation.
- Deterministic inheritance foundation, pedigree analysis, inbreeding checks, and breeding eligibility.
- Evidence-graded species biology profiles and a starter breed/line catalogue with 52 sourced entries.
- Breed visual descriptor catalogue with 18 evidence-backed phenotype profiles; missing evidence is not fabricated.
- Population-level growth references for all seven playable species. The register preserves population scope, source provenance, and limitations in docs/biology/GROWTH_REFERENCE_COVERAGE.md.
- Individual avian egg/clutch lifecycle, laying/fertilization, incubation profiles, hatchery batches, telemetry assessment, embryo inspection, and hatchling identity/genotype foundations.
- Mammalian birth/offspring identity and genotype inheritance workflow.
- Growth/feed/ration primitives, farm-scoped feed stock, atomic multi-ingredient ration consumption, health observations/cases/interventions, and individual production traceability.
- Traceable production lots and sales linked to farm cash atomically.
- Decimal farm cash ledger, animal valuation based on time-bounded observed market quotes, animal sale/ownership transfer, and measured meat processing.
- Flexible default-template, modified-template, and freeform building construction with compliance checks, capacity calculations, and cost estimation.
- Placed building instances with construction progress, condition, operational state, and immutable maintenance history.
- Staff contracts, role/skill/wage history, accrued daily payroll, all-or-nothing finance settlement, and one-active-task assignments linked optionally to playable species and operational buildings.
- Horse genetics/readiness foundations, race ranking/prize settlement, Thoroughbred growth/conformation references, and append-only career statistics.
- SQLite persistence for animal identity/lineage, events, world clock, feed, finance, production, health, genetics, horse career, buildings, ownership, staff payroll, assignments, and Astra care assessment queue snapshots with source-observation provenance.
- Transactional schema migrations 0001–0032 with SHA-256 checksums, SQLite backup/restore, and named save slots.
- A pinned CC0 cattle source asset with three generated and committed FBX LODs (24,480 / 7,000 / 900 visual triangles), a shared 29-bone skeleton, and four LOD0 animations. Blender validates centered pivots and LOD bounds within 5 cm; the source remains breed-unassigned. Unity Editor import, prefab/controller generation and visual review are still pending.

These are bounded foundations, not proof that every species is complete. See the species matrix and project status for exact scope limits.

## Unity 6 prototype scaffold

The UnityProject folder contains:
- Shared local Core and Species packages referencing the repository domain code.
- An Editor command to generate the initial farm prototype scene.
- A 3D farm blockout with barn, paddocks, feed silo, water troughs, trees, and a free-fly camera.
- Seven primitive animal placeholders, a WorldClock/economy HUD, and an operator-driven Astra care workbench with persistent observation provenance and deterministic queue ranking.
- Cattle art tooling: run the Blender 5.3+ script in `tools/blender/import_cc0_cattle_vertical_slice.py`, or use the committed FBX files under `UnityProject/Assets/Art/Cattle/Imported`; after Unity imports them, run Livestock Dynasty → Build Cattle Vertical Slice Prefab.

The animals are temporary low-poly primitives, not realistic breed-specific models or rigged animations. The prototype initializes SQLite, restores the world clock and permanent animal IDs, persists feed ingredient profiles/stock/individual feed settlement, refreshes the cash HUD from the finance ledger, and persists prototype barn placements with atomic construction debits. Named SQLite save slots are paired with a versioned Unity scene sidecar; loading checks that both files belong to the same save generation before restoring. The merged PR #41 adds a manual measured-dairy workflow: player-entered milk quantities are recorded against an identified female cattle animal, accumulated into traceable production lots, and sold through atomic stock/finance settlement. This is not yet an automated lactation or milking simulation. Unity Editor compilation, native SQLite runtime loading, full end-to-end farm save/load, playtesting, and a distributable PC build remain open.

## Technology direction

- Target platform: PC
- Engine: Unity 6 LTS
- Rendering: URP
- Domain/application code: C#
- Persistence: SQLite for single-player; PostgreSQL is a future server option
- 3D content: Blender

## Repository layout

- src/LD.Core/ — domain identity, simulation time, finance, health, reproduction, genetics, feed, and event foundations
- src/LD.Species/ — seven species profiles, breed/visual catalogues, growth references, construction, production, and horse racing
- src/LD.Persistence/ — SQLite database initialization and persistence adapters
- UnityProject/ — Unity 6 scaffold and first 3D farm blockout
- database/migrations/ — versioned SQLite schema migrations 0001–0032
- tests/LD.Core.Tests/ — automated domain and persistence tests
- tests/validate_sqlite_schema.py — relational schema and constraint validation
- tests/validate_unity_scaffold.py — Unity project/package static validation
- docs/ — project status, roadmap, species completion matrix, and research notes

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

1. Complete evidence-backed individual-level growth, nutrition, welfare, veterinary, production, and reproduction simulation independently for all seven species.
2. Connect staff task assignments and skill efficiency to production, feeding, cleaning, veterinary, and horse-training output.
3. Finish the operational farm economy: machinery, logistics, processing, storage, contracts, debt, maintenance, and meaningful late-game money sinks.
4. Complete horse training progression, fatigue, injury/recovery, race discipline rules, and breed-aware performance.
5. Complete whole-farm save/load orchestration for all intended gameplay state.
6. Open and compile the Unity project in Unity Editor; generate/playtest the scene and integrate persistence.
7. Replace blockout animals with realistic breed-specific models, rigs, animations, and materials.
8. Run end-to-end gameplay, persistence, performance, and release tests; produce a PC player build.

A species is not marked DONE until its evidence, gameplay, tests, economy hooks, and Unity integration gates are satisfied.

See docs/PROJECT_STATUS.md, docs/SPECIES_COMPLETION_MATRIX.md, docs/DEVELOPMENT_ROADMAP.md, and docs/biology/GROWTH_REFERENCE_COVERAGE.md.
