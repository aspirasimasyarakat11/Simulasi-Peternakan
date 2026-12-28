# Project Status — Livestock Dynasty

Last updated: 2026-12-25

> Baseline reconciliation: PR #157 is merged as `0b80c4b645c803c7509ea264ed9fff876e554e0e`. Its GitHub Actions run `51468984739` passed build, .NET Standard 2.1 persistence build, 511 automated tests, SQLite schema validation, Unity scaffold validation, and cattle asset pipeline static validation. The Blender 5.3.0 cattle FBX build and asset publication remain reproducible through the dedicated workflows. The repository contains 38 versioned SQLite migrations on this branch (migration 0038 adds current-ownership validation for horse training).

## Confirmed project decisions

- Project name: Livestock Dynasty.
- Initial platform target: PC.
- Engine direction: Unity 6 LTS + URP.
- Playable species: cattle, chicken, goat, sheep, pig, domestic duck, and horse.
- Bees and fish are deferred.
- Every animal is intended to have a permanent identity, lineage, genetics, phenotype, condition, ownership, and event history.
- Scientific/reference data is kept separate from player-world save data.
- Farm buildings must support ready-made templates, modified templates, and free construction.
- Construction changes incur material, labor, complexity, and site-preparation costs while preserving species welfare, safety, and capacity requirements.
- The economy must give money meaningful long-term uses.

## Current verified snapshot

<badge color="success">Astra care persistence and Unity integration PR checks passed</badge>

- Release test build: 0 errors.
- Automated tests: 511 passed, 0 failed, 0 skipped in PR #157 workflow run `51468984739`.
- SQLite schema validation and Unity scaffold validation passed with migrations 0001–0032 in the latest baseline; migration 0033 adds append-only piglet neonatal observations and is under CI verification in PR #192.
- LD.Persistence builds for both net8.0 and netstandard2.1.
- SQLite schema validation covers all seven playable species, animal lineage, feed, finance, production, health, genetics, horse career/training, buildings, ownership, staff payroll, staff assignments, horse-training staff work, historical trainer-skill audit, trainer capacity guards, and horse recovery observations.
- Unity scaffold static validation checks the Unity 6 project metadata, local packages, assembly definitions, prototype scripts, persistence lease coverage, and strict cattle LOD/rig/animation acceptance logic.
- Astra now has a deterministic care-priority engine, a provenance bridge from recorded health observations, append-only decision-trace persistence (migration 0032), and an operator-facing Unity care queue workbench. The workbench reloads observation IDs, records operator observations, accepts explicit normalized assessment inputs, validates provenance, ranks actions deterministically, and persists queue positions. It does not diagnose or prescribe treatment. The broader Astra orchestrator, species/domain auto-assessment adapters, staff/farm task planning, and optional LLM adapter remain open.
- [GitHub Actions #51243717534](https://github.com/aspirasimasyarakat11/Simulasi-Peternakan/actions/runs/51244778015)

## Implemented foundations

### Animal identity, biology and genetics
- Permanent animal identity, lifecycle, lineage, species/breed validation, and append-only event sequencing.
- Age-based growth assessment, sourced age-band comparison, avian laying, mammalian breeding eligibility, and gestation start now require verified birth time; unknown birth time is never treated as the zero-hour sentinel.
- Deterministic inheritance foundation, pedigree analysis, inbreeding and relationship checks, and breeding eligibility.
- Evidence-graded species biology profiles and sourced starter reproductive-duration references for all seven species.
- Starter breed/line catalogue with 52 sourced entries and production-purpose tags; unsupported origin data remains explicitly unknown.
- Separate visual descriptor catalogue with 18 evidence-backed phenotype profiles; missing evidence is not fabricated.
- Initial population-level growth references now cover all seven playable species. Details, source provenance, population scope, and limits are in [Growth Reference Coverage](biology/GROWTH_REFERENCE_COVERAGE.md).
- Individual avian egg/clutch lifecycle, incubation profiles, hatchery batches, telemetry assessment, embryo inspection, and hatchling identity/genotype foundations.
- Mammalian birth workflow creates offspring identity, links dam/sire, inherits genotype, and completes gestation only after successful offspring creation.
- Cattle beef/dairy starter profiles, goat/sheep reproductive and production references, pig litter management, horse Thoroughbred growth/conformation references, and horse racing/career foundations.

### Feed, production and animal care
- Feed ingredient nutrient model, ration evaluation, farm-scoped feed inventory, and atomic multi-ingredient ration consumption.
- Individual offered-feed events are recorded with cost and immutable ingredient-level nutrient snapshots; per-animal history and ration-line detail can be read back and survive SQLite backup/restore. This is offered-feed accounting, not a claim of voluntary intake or nutrient assimilation.
- Individual production records, lot traceability, production summaries, quality aggregation, and measured carcass processing.
- Production lot inventory and sales are linked to farm finance atomically.
- Persistent Unity production workbenches now cover measured cattle milk, chicken/domestic-duck egg laying, female-goat milk, and sheep fleece. Piglet neonatal care now has an append-only SQLite store and a Unity prototype workbench for registered-piglet selection, measured birth weight, observed vigor, colostrum timing/volume/Brix, nursing-sow identity/cross-fostering, survival observations and notes. Unity Editor/Play Mode interaction remains unverified. They follow the selected registered animal, require explicit observations/measurements and traceable lots, and sell inventory through the shared SQLite finance workflow. These are player-entered measured events; automatic daily yield simulation and complete production curves remain open.
- PRs #183, #188 and #189 add/complete the cattle dairy workbench, goat-milk/sheep-wool workbench, and small-ruminant observation-note persistence. PR #187 fixes repeated refresh for invalid poultry selection. PR #180 fixes feed-target synchronization; PR #186 fixes invalid dairy selection refresh. The corresponding PR workflows passed; the post-merge main push for PR #188 also passed.
- A procedural farm-environment look-development builder is now committed with a detailed barn facade, roof seams, windows, hay bales, feed drums, crates, layered foliage, and deterministic tiled albedo textures for grass, earth, concrete, timber, barn wall, metal and hay. This is still procedural lookdev, not final authored/scanned art; Unity Editor scene generation and visual review remain pending.
- Individual condition snapshots, health observations, case lifecycle, and intervention records.
- Numeric species-stage feed formulations, complete disease catalogs, diagnostics, treatment protocols, vaccination schedules, and full welfare simulation remain incomplete.

### Economy, buildings and workforce
- Decimal cash ledger with categorized income/expenses, duplicate-reference protection, and overspend rejection.
- Animal sale settlement atomically debits buyer, credits seller, and transfers current ownership while preserving original identity.
- Animal valuation accepts only time-bounded observed quotes; it does not invent market prices.
- Default/modified/freeform building blueprints, welfare-related dimensions, capacity calculation, complexity/design fees, and material/labor estimates.
- Placed building instances persist coordinates, rotation, construction progress, structural condition, operational state, and immutable maintenance/construction history.
- Farm staff roster persists role, skill, daily wage, contract history, accrued full days, and individual payroll entries. Payroll is finance-linked and all-or-nothing if funds are insufficient.
- Staff can hold one active task assignment, optionally linked to a playable species and operational building. Assignment history is immutable and exposes a skill-efficiency multiplier.
- Staff-assisted individual feeding is settled atomically with feed stock deduction, farm cash debit, immutable ration/event history, and an append-only work record tied to the active feeding assignment. It enforces species targeting and elapsed capacity using saved skill; it is not itself a daily scheduled workload system.
- A daily whole-animal feeding workload assessor now estimates how many animals one feeding assignment can cover within a specified daily shift, respects assignment start/end and species scope, applies persisted skill, and reports unfinished herd count and unused hours. Work units per animal and base throughput are operational tuning inputs, not sourced biological feed requirements; this remains a planning estimate, not persisted completion of daily feeding.
- A deterministic work-capacity estimator converts assigned hours, base task rate, and skill into capped completed work units plus remaining work/time. Persisted staff assignments expose this estimate directly using their saved skill level, with tests for full and partial capacity. This is still a planning estimate for generic work demand. Horse training now also records completed trainer work against the matching staff assignment; other task execution adapters remain incomplete.
- Staff productivity is connected to an atomic per-animal feeding operation and a tested daily herd workload estimator. Horse training now has an atomic session-plus-staff-work persistence path, with assignment scope, time-window, elapsed-capacity, trainer-overlap, and historical skill/efficiency audit validation. Post-session heart-rate and respiration observations are stored with protocol and environment metadata; comparisons are descriptive only. The workbench also compares recorded workload in two equal 168-hour simulation windows, reporting minutes by intensity, recorded distance coverage, and duration-weighted measured heart rate. This is a reporting view, not a biological threshold or training prescription. Cleaning, veterinary, and production operation adapters remain incomplete. Equipment, logistics, processing chains, contracts, debt, and meaningful late-game money sinks remain incomplete.

### Persistence and save slots
- SQLite migrations 0001–0032 cover core schema, feed, finance, production, health, genetics, horse career and training, building blueprints, ownership, production lots, building instances, staff payroll, staff assignments, offered-feed and disappearance history, treatment-cost history, birth-time confidence, feed ingredient profiles, prototype scene building placements, append-only staff task-work records, horse-training staff work, historical trainer-skill audit, trainer capacity guards, and post-session horse recovery observations. Migrations 0026–0028 add avian egg/clutch lifecycle, laying schedule history, and mating history; 0029–0030 add mammalian reproductive cycles and immutable breeding policy snapshots; 0031 adds append-only cattle neonatal observation records; 0032 adds append-only Astra care assessment snapshots and normalized source-observation provenance.
- Migration runner applies versioned migrations transactionally, records SHA-256 checksums, and rejects checksum drift.
- Persistence adapters cover animal identity/lineage, append-only events, world clock, feed stock, finance, production, condition/health, genetics, horse career, building blueprints/instances, ownership transfers, staff contracts/payroll, staff assignments, immutable individual offered-feed events with ingredient-level ration snapshots, feed ingredient profiles, atomic feed settlement, horse training/session staff-work history, historical trainer-skill snapshots, and append-only post-session recovery observations.
- SQLite backup/restore validates integrity and foreign keys.
- Named save slots support safe identifiers, metadata, atomic file replacement, list/restore/delete, and round-trip tests.
- Save slots snapshot the current SQLite database, but not all intended gameplay state exists in persistence yet. Complete farm-state orchestration, animal growth/condition progression snapshots, equipment, and all future gameplay aggregates remain open.

### Unity 6 client scaffold
- UnityProject contains a Unity 6 project scaffold.
- Local Core and Species packages reference the shared domain source.
- An Editor menu command generates a prototype farm scene.
- The prototype creates a small 3D farm blockout, seven distinct primitive animal placeholders, a free-fly camera, and a WorldClock/economy HUD. SQLite runtime wiring covers clock checkpoints, permanent animal IDs, feed ingredient profiles/stock/individual feed settlement, cash balance, prototype barn placement, named save-slot/scene-sidecar pairing, and Astra care observations/assessment queue snapshots. The Astra workbench is operator-driven and provenance-linked; it is not an autonomous clinical diagnostic system. Manual measured milk recording is linked to a female cattle identity and traceable production lot; lot sales atomically decrement inventory and credit the farm ledger. A prototype horse-training workbench records completed sessions for a selected registered horse and can optionally hire/assign a trainer whose session work and historical skill snapshot persist together. It also records post-session heart-rate/respiration measurements with a player-defined protocol and minute mark, shows descriptive comparisons only for matching protocol/time checkpoints, and summarizes current versus previous seven-day simulation-time training volume. It does not diagnose or automatically score fitness, fatigue, or injury. This is not yet automated lactation or milking.
- The running prototype still displays primitive animal placeholders for most species because Unity Editor import and prefab generation have not yet been verified. Cattle source FBX LODs are committed, but their Unity prefab/controller generation and visual review remain pending. The Unity Editor prefab builder now performs post-save reload validation for three descending LODs, one configured hero Animator, four required states, valid skinned meshes/materials, shared-skeleton bone references, and an interaction collider. The animal inspection panel exposes Idle/Graze/Walk/Trot preview controls only for rigged actors; these controls are explicitly presentation-only and do not mutate simulation behaviour. CI validates the code paths and scaffold, but does not execute Unity Editor prefab generation or play-mode visuals. However, the pinned CC0 cattle source has now been processed by Blender 5.3.0: three FBX LODs (24,480 / 7,000 / 900 triangles) with a shared 29-bone skeleton, four animation clips on LOD0, normalized pivots, and LOD bounds within 5 cm are committed under `UnityProject/Assets/Art/Cattle/Imported`. The source remains breed-unassigned. Unity Editor import, generated LODGroup/Animator Controller, runtime animation and visual review remain open.
- Unity Editor compilation, native SQLite runtime loading, full farm save/load orchestration, complete gameplay integration, scene playtesting, and a distributable player build have not been verified.

## Not complete / release gates

1. Implement and test seven independent individual-level species runtime modules for growth, reproduction, production, welfare, and health. Population references are inputs, not proof that the species are complete.
2. Expand breed-, sex-, age-, production-stage-, and region-specific biological data with evidence and uncertainty ranges.
3. Extend staff productivity beyond the tested daily feeding workload estimator into persisted daily feeding execution, cleaning, veterinary, production, and horse-training operations.
4. Complete species-specific rations, water demand, environmental stress, housing standards, disease/diagnostic systems, and veterinary workflows.
5. Finish the economy: processing, storage, contracts, debt, machinery, maintenance, logistics, market-data ingestion, and meaningful money sinks.
6. Complete adaptive horse training, fatigue/injury/recovery modeling, race discipline rules, and breed-aware performance.
7. Open and compile the Unity project in Unity Editor, generate/playtest the scene, integrate persistence, and build a PC player.
8. Replace blockout animals with realistic breed-specific models, rigs, animations, and materials.
9. Complete whole-farm save/load orchestration and run end-to-end gameplay, persistence, performance, and release tests.

A species or subsystem must not be marked DONE until implementation, relevant tests, and evidence-backed biological parameters are in place.


## Cattle presentation integration update

- Added a simulation-event bridge from successful feed recording to the matching animal actor's authored Graze presentation state.
- The feed workbench emits the event only after the feeding operation has succeeded; presentation-listener failures are isolated so they cannot misreport or undo a committed feeding record.
- The Unity actor remains presentation-only: feed quantities, nutrient adequacy, health, and biological state remain owned by domain/persistence services.
- This is an event-driven prototype integration, not a complete autonomous locomotion/feeding AI. Runtime Unity Editor and Play Mode verification remain pending.


## Horse training presentation integration update

- A successfully persisted horse-training session now publishes an event keyed by the captured permanent Horse AnimalId.
- The inspection controller routes the event to the matching actor and reports the saved session when that horse is selected.
- Training discipline/intensity are not treated as proof of a particular gait; no Walk/Trot animation is inferred from a completed-session record.
- Presentation-listener failures are isolated from the persisted training transaction. Unity Editor Play Mode verification remains pending.


## Prototype save snapshot validation update

- The JSON scene sidecar is validated before SQLite restore or scene mutation.
- Validation now rejects unsupported species, duplicate scene IDs, duplicate permanent AnimalIds, non-finite positions, invalid/zero quaternions, and invalid building transforms.
- These checks prevent malformed or internally inconsistent sidecar data from being used to rebuild the visible farm. The SQLite save slot remains authoritative for persisted domain records.
- Static CI validation covers the guard clauses; actual Unity runtime load testing remains pending.


### Prototype save/load identity preservation
- [x] Persist the actor's observed/known sex in the Unity scene sidecar so restored male/female poultry retain the same presentation identity and permanent AnimalId.
- [x] Upgrade schema-2 sidecars by treating absent sex as explicitly unknown; do not guess a sex or replace the permanent identity.
- [x] Allow legacy unknown-sex poultry actors to reconnect to their existing known-sex SQLite identity during restore.
- [ ] Verify male/female poultry save-load identity round-trip in Unity Editor Play Mode.


### Serialized farm save/restore operations
- [x] Prevent overlapping save and load operations from racing on the named SQLite slot or scene sidecar.
- [x] Pause periodic world-clock writes while the full farm save/restore transaction is active.
- [x] Reset the periodic clock-save accumulator after a completed save or restore so an immediate autosave cannot overwrite the just-restored clock.
- [ ] Verify repeated button presses and interrupted save/restore behavior in Unity Editor Play Mode.


### Farm save/restore lifecycle-write isolation
- World-clock persistence now rejects lifecycle-triggered writes while farm save/restore is active; the explicit save/restore path may still drain the semaphore-protected in-flight clock write before taking or restoring the database generation.
- This closes the application pause/quit callback race that remained after periodic autosave was suspended. A shared farm-operation coordinator has since been integrated with named save-slot save/restore and the listed gameplay workbench mutation paths. Remaining persistence write paths still require an explicit audit before claiming an application-wide guarantee.
- Static scaffold assertions cover the gate and explicit drain; Unity Editor pause/quit interruption tests remain pending.


### Farm persistence operation coordination update (2026-12-23)
- [x] Add a fair shared coordinator per active `SqliteDatabase`: gameplay mutation leases may coexist; queued exclusive operations drain current mutations and block new mutations.
- [x] Make named SQLite save-slot creation and restore hold an exclusive lease for the complete snapshot/restore operation.
- [x] Guard persistent writes in feed ingredient registration, stock receipt and feed settlement; animal registration; mammalian gestation and birth delivery; avian laying schedules, condition observations, laying attempts, egg sales, mating, fertilization, incubation, candling, parent genotype and hatchling registration; horse training and trainer hiring/assignment; animal genotype entry; measured poultry condition observations, and Astra care observations/queue persistence.
- [x] Add integration coverage proving save and restore wait for active mutation leases. CI passed domain build, Unity-compatible persistence build, xUnit, SQLite schema, Unity scaffold, and cattle asset pipeline checks.
- The world clock remains on its existing lifecycle/save-load guard and semaphore drain path. Its save is explicitly drained before a named snapshot; it is not nested inside a mutation lease.
- This is an integrated coordination layer for the listed active workbench paths, not yet a universal interception of every persistence store. New and currently unguarded persistent write paths must acquire `database.Operations.EnterMutationAsync()`.
- Unity Editor compilation, native SQLite runtime loading, Play Mode concurrency stress, pause/quit interruption, and full restore-failure recovery remain unverified.


### Full Unity save/restore lease and remaining mutation paths (2026-12-23)
- [x] Keep the same exclusive farm-operation lease across the complete Unity save flow, including SQLite snapshot creation and scene-sidecar pairing.
- [x] Keep the exclusive lease across SQLite restore, actor/building reconstruction, permanent identity reconnection, and workbench refresh.
- [x] Add mutation leases to measured milk recording, milk-lot sale, and purchased prototype barn placement.
- Save-slot APIs retain their safe standalone methods and expose explicit under-existing-lease methods for the Unity orchestration path. Those methods require the exact active exclusive lease object, preventing an unrelated caller from borrowing another operation's global exclusive state.
- Clock persistence remains separately drained before entering the exclusive phase; Unity Editor Play Mode testing is still required.


### Save-slot lifecycle coordination (2026-12-23)
- [x] Save and restore acquire exclusive farm-operation leases.
- [x] Delete now acquires the same exclusive lease, so it cannot race an active mutation, save snapshot, or restore.
- [x] Caller-held snapshot APIs validate the exact active lease; foreign and expired leases are rejected by integration tests.


### Unity 6 rendering foundation (2026-12-23)
- [x] Pin Universal Render Pipeline 17.0.3 for the Unity 6000.0.0f1 project.
- [x] Add an idempotent Editor setup path that creates a dedicated Universal Renderer Data asset and URP Pipeline asset, assigns the pipeline globally, and applies it across all quality levels.
- [x] Make cattle prefab validation reject a non-URP active quality configuration.
- Unity Editor package resolution, asset creation, render-pipeline activation, and Play Mode visual validation remain pending because no licensed Editor run has been executed.


### Cattle URP material conversion (2026-12-23)
- [x] Convert imported FBX materials to dedicated URP/Lit material assets during prefab generation.
- [x] Preserve base-colour texture, tint, UV scale/offset, normal map, and available metallic/occlusion/emission inputs.
- [x] Validate every LOD uses URP/Lit and retains a base-colour texture; require the hero LOD0 normal map.
- Unity Editor import/texture extraction and actual prefab validation remain pending; static checks cannot prove Unity's FBX importer exposes every embedded texture property.


### Cattle URP look-development scene (2026-12-23)
- [x] Add an Editor builder for a dedicated cattle URP lookdev scene with neutral studio ground, ambient lighting, key/fill/rim lights, reflection probe, and close-up camera.
- [x] Add a batch-mode entry point with explicit PASS/FAIL markers.
- This is a material/lighting review scene, not the final gameplay farm environment. Unity Editor execution and visual review remain pending.


### Unified Unity Editor validation entry point (2026-12-23)
- [x] Add one Editor batch method that builds the URP cattle prefab, creates the lookdev scene, and validates LODs, URP/Lit base maps, hero normal map, camera/lights/reflection probe, and saved scene path.
- [x] Document the exact Windows/Linux Unity 6000.0.0f1 batch commands and PASS marker.
- The Editor batch method is committed but has not yet been run in a licensed Unity Editor; visual review and player-build smoke test remain pending.


### SQLite connection-level save/restore barrier (2026-12-23)
- [x] Register every application SQLite connection until it closes.
- [x] Exclusive database access blocks new connections and waits for active connections to drain before backup or restore.
- [x] Backup/restore use a validated bypass connection while the exclusive database lease is held.
- [x] Add tests for connection blocking, cancellation recovery, backup drain, and restore drain.
- This complements FarmPersistenceCoordinator: operation leases prevent coordinated mutations from starting, while the connection barrier also drains existing direct SQLite connections. Unleased in-memory work that has not opened a database connection still requires mutation-lease coverage.


### Scene animal registration persistence coordination (2026-12-23)
- [x] Guard startup database initialization writes with a mutation lease.
- [x] Guard public scene-animal registration with a mutation lease.
- [x] Add an exact-exclusive-lease registration path for restore-time scene reconstruction, avoiding nested mutation acquisition while the farm is exclusive.
- All identified Unity workbench write handlers now have mutation leases; world-clock persistence remains protected by its dedicated semaphore and save/restore lifecycle guard.


### Strict cattle LOD skeleton acceptance (2026-12-24)
- [x] Batch validator now derives the allowed bone set only from the hero Animator transform hierarchy.
- [x] Lower LOD renderers must reference only hero skeleton transforms, with matching mesh bind-pose and bone counts.
- [x] Validate descending LOD thresholds, exactly one configured Animator, and Idle/Graze/Walk/Trot controller states.
- The stricter validator is source-checked in CI; actual Unity Editor execution remains a separate required gate.


### Cattle animation and LOD transition validation (2026-12-24)
- [x] Require animated LOD cross-fades, not only three ordered LOD thresholds.
- [x] Require root motion disabled for simulation-driven animal locomotion.
- [x] Require Idle/Graze/Walk/Trot states to reference non-empty looping AnimationClips.
- Unity Editor runtime playback and visual transitions still require the separate Editor/Play Mode acceptance run.


### Lower-LOD skinning bind-pose correction (2026-12-24)
- [x] Lower LOD meshes are copied into persistent generated mesh assets before prefab serialization.
- [x] Recalculate every lower-LOD bind pose against the authoritative hero skeleton and final renderer transform after bone rebinding.
- [x] Batch validator checks lower LOD mesh provenance and each bind-pose matrix against the expected hero-rig matrix.
- This is source-validated in CI; Unity Editor generation and Play Mode LOD switching remain pending.


### Feeding animation event cue (2026-12-24)
- [x] A recorded feeding event now plays a short Graze presentation cue and automatically returns the visual actor to Idle.
- [x] The cue is explicitly presentation-only; its display duration does not alter simulated feeding duration, intake, welfare, or behaviour.
- [x] Manual animation previews cancel an active cue so inspection controls remain predictable.
- Source-level validation is covered by CI; Unity Play Mode timing remains unverified.


### Cattle look-development render setup validation (2026-12-24)
- [x] Editor acceptance now inspects camera tag/framing/HDR and clipping planes.
- [x] Require a directional key light with soft shadows plus valid point fill/rim lights.
- [x] Require an enabled realtime reflection probe and URP/Lit ground material.
- These checks validate scene configuration only; final visual quality still requires an actual Unity render and human review.


### Cattle Animator transition acceptance (2026-12-24)
- [x] Require the Animator Controller's Activity parameter to be integer typed.
- [x] Require each Idle/Graze/Walk/Trot state to be reachable from Any State using its exact Activity value.
- [x] Reject exit-time-dependent or self transitions and excessively long cross-fades.
- CI validates controller-building source and transition acceptance rules; generated controller transitions still require Unity Editor validation.


### Cattle interaction and LOD bounds acceptance (2026-12-24)
- [x] Editor validator checks the interaction CapsuleCollider exists, is enabled and vertical, and has finite positive dimensions.
- [x] LODGroup reference size and local reference point must be finite and valid.
- [x] Lookdev scene must retain its configured ambient/reflection lighting mode.
- Static CI checks cover validator source; actual prefab collider fit and camera/LOD behaviour still require Unity Editor Play Mode review.


### Cattle interaction collider coverage (2026-12-24)
- [x] Increase the generated vertical capsule radius to cover the full horizontal renderer bounds rather than a narrow 28% approximation.
- [x] Editor validation compares collider world bounds against the combined visible bounds across all production LOD renderers, with a small numerical tolerance.
- Static checks verify the coverage gate exists; actual collider shape and click selection still require Unity Editor Play Mode review.


### Runtime selection marker resource lifecycle (2026-12-24)
- [x] Animal actors retain ownership of their runtime-created selection marker material.
- [x] Destroy the material when the actor is destroyed, using the appropriate play/edit mode cleanup path.
- Static source checks cover ownership and cleanup; repeated spawn/despawn memory behaviour still requires Unity Play Mode profiling.


### Farm-scoped horse training history update (2026-12-25)

- [x] Add migration 0038 to validate that a newly recorded training session belongs to the horse's current owning farm, rather than relying on the legacy `animals.farm_id` field.
- [x] Require any named trainer to belong to the same farm at session insertion; recovery observations must match the immutable session's horse and farm.
- [x] Add farm-scoped horse training and recovery read APIs while preserving global reads for explicitly cross-farm career summaries.
- [x] Add integration coverage for ownership transfer, session-time farm attribution, recovery isolation, blank farm identifiers, and farm-wide training history queries.
- **Validation:** PR #257 was merged after fresh GitHub Actions passed the domain build and all 22 domain test shards, Unity-compatible persistence build, SQLite schema validation, and Unity scaffold validation. This verifies the automated checks listed by that workflow; Unity Editor runtime and Play Mode verification remain pending.
- Unity Editor runtime and Play Mode verification remain pending.


## Verified follow-up milestones (2026-12-28)

- PR #258 — merged as a seven-species feed-ration preflight test expansion. The tests confirm the shared ration evaluator accepts explicitly matched species profiles without consuming inventory. Synthetic nutrient fixtures are test plumbing only and are not biological feeding recommendations.
- PR #259 — merged as commit `61dc7f71258903cdadfe8b836a181f37ae05f5bb`. Adds provenance- and review-gated daily clean-water provision profiles, population matching, and a read-only requirement-versus-availability assessment. No production water requirement profiles are thereby approved or populated.
- PR #260 — merged as commit `edb9f2f18bd22e26bba480813ca5a38a0f896b00`. Adds provenance- and review-gated ambient temperature / relative-humidity reference profiles and a read-only assessment scoped to species, breed population, animal class, and production stage. Its synthetic test values are not husbandry limits or heat-stress diagnoses.
- PR #260 GitHub Actions run `52201689880` passed the project/data validation job and all 20 domain test shards, including domain build, Unity-compatible persistence build, SQLite schema validation, Unity scaffold validation, and cattle asset-pipeline static validation.
- These additions are assessment foundations only. Environmental interactions, temperature-humidity index, ventilation, exposure duration, disease diagnosis, treatment protocols, and complete welfare simulation remain open.
- Latest confirmed main commit after PR #260: `edb9f2f18bd22e26bba480813ca5a38a0f896b00`.
