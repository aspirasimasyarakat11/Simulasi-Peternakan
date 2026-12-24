# Livestock Dynasty — Development Roadmap

This roadmap tracks implementation, not design approval. A feature is complete only when source, automated tests, and integration evidence exist. A checked item may still have a clearly stated scope limit below.

## Milestone 0 — Repository and domain foundation
- [x] Repository baseline and project scope
- [x] Core identity, simulation time, lifecycle, event envelope
- [x] Species module contract and seven-species allowlist
- [x] .NET Standard 2.1 domain project structure
- [x] .NET 8 automated test project and GitHub Actions workflow added
- [x] World clock snapshot and persistence contract
- [x] Event journal sequencing coordinator
- [x] PR #110 workflow run #51345193661 and PR #111 workflow run #51345722491 completed successfully: build, netstandard2.1 persistence build, automated tests, SQLite schema validation, and Unity scaffold validation passed. The Astra persistence and Unity workbench changes are merged to main as `0f554d496ffb5bd98a081bd56a784a2adb186e47`; exact test count is not restated without the test log.
- [x] Initial SQLite schema executed in CI; SQLite animal repository, append-only event store, and world-clock snapshot adapters implemented and round-trip tested
- [x] Versioned migration runner with immutable SHA-256 checksums and transactional migrations
- [x] SQLite durable farm feed stock with atomic receipt/consumption and stock-underflow protection
- [x] Append-only farm finance persistence with transactional balance validation, currency consistency, chronological ordering, and unique references
- [x] Traceable animal-level production persistence with farm/animal ownership validation, output/lot/stage/quality fields, and immutable records
- [x] Immutable genotype allele-pair persistence and timestamped genetic merit evaluation snapshots
- [x] Persistent official horse career results and derived career summaries
- [x] Persistent farm-owned building blueprint library with material/labor cost breakdown
- [x] Separate current animal ownership from original identity; transactional, chronological transfer history with seller/chronology enforcement
- [x] Atomic animal sale settlement: buyer debit, seller credit, and ownership transfer commit or roll back together
- [x] SQLite database backup/restore with integrity and foreign-key validation
- [x] Named SQLite save slots with metadata, safe slot IDs, atomic file replacement, list/restore/delete, and integrity validation
- [x] Farm staff roster, role/skill/wage contract history, accrued daily payroll, and atomic finance settlement
- [x] One-active-task staff assignment, optional species/building targets, skill-efficiency projection, and immutable assignment history
- [x] Unity-compatible .NET Standard 2.1 persistence target, explicitly built in CI
- [x] Immutable per-animal offered-feed event and ingredient-level ration snapshots persisted in SQLite; history and ration details survive backup/restore
- [x] Atomic staff-assisted individual feeding with active assignment/species validation, saved-skill elapsed capacity, and append-only work log in the same transaction as stock/cash/feed settlement
- [x] Daily whole-animal feeding workload assessor: skill-scaled capacity, shift window bounded by assignment start/end, species-scope validation, whole-animal completion, and remaining herd/unused hours reporting. Operational work units are configurable and are not biological feed requirements.
- [x] Unity runtime persists and restores world clock checkpoints, permanent AnimalIds, feed ingredient profiles/stock, and atomic individual feed settlement
- [x] Unity prototype cash HUD reads the SQLite ledger; prototype barn placements/construction debits persist atomically.
- [x] Persistent cattle dairy workbench follows the selected registered female cow, requires verified calving/lactation inputs and measured milk/quality, persists traceable lots, and sells inventory through farm finance.
- [x] Persistent poultry workbench follows selected registered female chickens/domestic ducks, records measured condition, processes individual due laying attempts, persists egg lots, and supports traceable egg sales.
- [x] Persistent small-ruminant workbench records measured female-goat milk (verified kidding/lactation) and sheep fleece (shearing event), persists observation notes and traceable lots, and sells stock through farm finance.
- [x] Append-only SQLite piglet neonatal care observation ledger for measured birth weight, vigor, colostrum timing/volume/Brix, nursing sow/cross-fostering, survival observations and notes; farm/species/birth-time validation and persistence tests added.
- [x] Unity prototype farrowing/piglet-care workbench for recording and reviewing append-only piglet observations; Editor/Play Mode verification remains pending.
- [ ] Complete farm-state load orchestration for constructed building instances, staff, equipment, inventory, genetics, and clock

## Milestone 0.5 — Astra intelligence and orchestration
- [x] Deterministic animal-care priority engine with welfare-risk, time-urgency, evidence-confidence ordering and stable tie-breaking
- [x] Candidate provenance, permanent animal identity, finite normalized-signal validation, and duplicate-action protection
- [x] Bridge recorded health observations to explicit domain/operator assessments with permanent animal identity and temporal provenance validation; no clinical thresholds are invented
- [x] Persist append-only care assessment snapshots, queue positions, engine version, and normalized source-observation links (migration 0032)
- [x] Expose the operator-driven care queue in Unity; reload source observations, accept explicit normalized signals, rank deterministically, and persist queue snapshots
- [ ] Add species/domain auto-assessment adapters only when evidence-backed rules and validation tests exist
- [ ] Add idempotent care-command application and broader explainable decision traces
- [ ] Add constraint-aware staff/farm task planning and economic forecasting
- [ ] Add optional LLM adapter only after offline deterministic workflows are complete

## Milestone 1 — Genetic identity and breeding
- [ ] Species-specific chromosome / locus definitions and validated species trait maps
- [x] Genotype, genetic evaluation, phenotype/condition observations represented as separate concepts
- [x] Deterministic seeded inheritance foundation
- [x] Age-based growth, avian laying, mammalian breeding eligibility, and gestation require verified birth time; unknown birth-time sentinels cannot create false maturity
- [x] Pedigree graph analysis, inbreeding coefficient, and relationship checks
- [x] Breeding eligibility checks and configurable gestation/incubation cycle aggregate
- [x] Individual avian egg and clutch lifecycle primitives (fertility, incubation, candling, hatch/failure)
- [x] Configurable chicken/common-duck incubation profiles, environmental readings, and operating-envelope assessment
- [x] Incubation batch aggregate with capacity, tray positions, egg traceability, sensor history, and embryo inspection records
- [x] Chronological incubator telemetry validation and sample-based deviation summary (no inferred exposure duration)
- [x] Hatchling creation service with permanent identity, dam/sire pedigree, source-egg traceability, and genotype inheritance
- [x] Profile-driven chicken, duck, and Muscovy incubation duration resolver
- [ ] Full conception-to-birth / automatic egg laying, fertilization, incubation batch orchestration, embryo progression, and offspring creation workflow
- [ ] Genetic test observations that reveal but never mutate genotype

## Milestone 2 — Seven biological simulation modules
- [ ] Cattle
- [ ] Chicken
- [ ] Goat
- [ ] Sheep
- [ ] Pig
- [ ] Duck
- [ ] Horse
- [x] Versioned, sourced biological parameter schema and independent profile registry for all seven species
- [x] Starter reproductive-duration references seeded for all seven species, including a separate Muscovy duck incubation variant
- [x] Initial population-level growth-reference coverage for all seven species (Bali cattle, Ross 308 chicken, Kacang/PE goat, Garut sheep, commercial swine, Pekin duck, Thoroughbred horse)
- [ ] Species-validated nutrition, welfare, disease, growth, reproduction, and production data
- [x] Shared individual clinical observation, health-case lifecycle, and intervention record primitives
- [ ] Species-specific disease catalogs, diagnostic rules, treatment protocols, vaccination schedules, and welfare thresholds

## Milestone 3 — Farm operations and economy
- [x] Generic feed ingredient nutrient model, ration evaluation, feed stock, and atomic inventory consumption
- [x] Durable feed inventory persistence with farm-scoped stock and atomic consumption
- [x] Per-animal offered-feed history with read-back of ingredient quantities, dry matter, crude protein, metabolizable energy, and cost snapshots
- [ ] Validated species / production-stage feed formulation and ration planning
- [ ] Housing, welfare, capacity, sanitation, and environmental simulation
- [x] Individual animal production output record primitive with lot and production-stage traceability
- [x] Per-animal production ledger and output/unit aggregation
- [x] SQLite persistence for individual production records with append-only database constraints
- [x] Farm production summaries grouped by output type and unit, with quantity-weighted quality and lot/time coverage
- [x] Traceable production lot inventory with automatic stock creation from animal output records
- [x] Atomic production lot sales that decrement inventory and credit farm finance together
- [ ] Processing chains, contracts, and market pricing
- [x] Single-currency farm cash ledger with income/expense categories, running balance, reference de-duplication, and overspend protection
- [x] Persistent animal purchase/sale settlement with buyer affordability, seller proceeds, and ownership transfer in one transaction
- [x] Persistent individual animal condition snapshots and explicit health observations (not diagnosis)
- [x] Persistent inherited genotype loci and timestamped genetic evaluation history
- [x] Farm staff roster, role/skill/wage contracts, accrued daily payroll, and atomic finance settlement
- [x] One-active-task staff assignments with optional species/building targets and skill-efficiency projection
- [x] Deterministic staff task-capacity estimator with skill-scaled throughput, capped completion, and remaining-hours reporting (generic estimate only; actual operations still need adapters)
- [x] Initial staff-assisted feeding adapter: assignment/species validation, elapsed-capacity enforcement, and append-only work record committed atomically with feed settlement and integration tests
- [x] Persist completed horse-training staff work against matching `horse_training` assignments, with assignment-window, elapsed-capacity, overlap, and append-only safeguards
- [ ] Persist and execute daily scheduled herd feeding plans; connect staff efficiency to cleaning, veterinary, and production workloads
- [ ] Research, machinery, maintenance, logistics, and recurring operating costs
- [ ] Money sinks and scalable late-game progression

## Milestone 4 — Construction and world systems
- [x] Persist default/modified/freeform building blueprints with construction mode, capacity/welfare dimensions, and material/labor cost lines
- [x] Persist placed building instances with farm coordinates, rotation, construction progress, structural condition, operational state, and append-only history
- [ ] Ready-made in-game building template catalog
- [ ] Unity placement/rotation preview, collision checks, upgrade/demolition, and utility connectivity
- [ ] Template customization with complexity/material/labor cost
- [ ] Freeform construction with safety, capacity, and species compliance
- [ ] Terrain, utilities, roads, storage, and facility connectivity

## Milestone 5 — Horses and competition
- [x] Persist official horse race results and derived career summaries
- [ ] Breed-aware horse specialization and registries
- [ ] Flat racing, sprint, endurance, harness, and performance/show tracks
- [x] Persist measured horse training sessions and trainer work against horse-training staff assignments, including historical trainer-skill audit
- [x] Unity prototype workbench for selected-horse completed-session recording and optional trainer hire/assignment
- [x] Append-only post-session heart-rate/respiration observations with protocol and environment metadata
- [x] Descriptive comparison by matching protocol tag and minutes-after-end; no diagnostic thresholds or fitness scores
- [x] Current-vs-previous seven-day simulation workload summary with intensity minutes, recorded distance coverage, and duration-weighted measured HR
- [ ] Adaptive training progression, fatigue/injury/recovery modeling, rider, equipment, and event rules

## Milestone 6 — Game client and production content
- [x] Unity 6 project scaffold with local Core/Species packages and Editor scene generator
- [x] Initial 3D farm blockout, seven species placeholders, free-fly camera, WorldClock HUD, and temporary economy controls

- [x] Procedural farm-environment look-development builder with barn facade details, roof seams, windows, farmyard props, layered foliage, and generated tiled surface albedo maps; source/static validation only, Unity Editor render pending
- [x] Persistent production workbenches for cattle milk, poultry eggs, goat milk and sheep wool; these record measured events and sell traceable lots, not automatic daily yield

- [x] Prototype horse-training workbench connected to persistent training-session and trainer work records
- [x] Recovery observation capture and same-protocol/same-minute descriptive comparison
- [x] Seven-day workload trend panel; reporting-only, with no automatic biological thresholds
- [x] Register pinned CC0 cattle source asset and reproducible Blender 5.3.0 LOD ingestion/export pipeline
- [x] Execute Blender ingestion and generate all three FBX LODs; verify 29-bone skeleton, four LOD0 clips, ground-centered pivots, 5 cm bounds tolerance, published triangle counts and provenance; commit FBX assets to UnityProject
- [x] Add Unity Editor post-save prefab validation for three LODs, shared skeleton references, skinned meshes/materials, hero Animator/controller states, and interaction collider (PR #126; static/CI checks only)
- [x] Add presentation-only Idle/Graze/Walk/Trot preview controls to animal inspection for rigged actors (PR #127; static/CI checks only)
- [ ] Import FBX files, generate LODGroup prefab and Animator Controller in Unity Editor, and visually review mesh/rig/materials/animations
- [ ] Verify project compilation and scene generation in Unity Editor (farm-environment and cattle lookdev builders are committed but have not yet been run in a licensed Editor)
- [ ] Unity 6 LTS production client and URP project
- [ ] Realistic seven-species models, breed morphs, rigs, animation, and materials
- [ ] Farm UI, animal inspection, pedigree, production, and market interfaces
- [ ] Complete farm-state save/load and migration upgrades, performance profiling, accessibility, and packaging

## Current implementation limits
- Daily feeding workload planning now calculates whole-animal throughput for a species-scoped staff assignment and shift, using configurable operational work units and saved skill. It is an estimate only: daily jobs are not yet scheduled/persisted, and actual animal-by-animal feed stock/cash settlement still occurs through the individual feeding adapter.
- The Unity 6 project scaffold and prototype source are statically validated in CI, but no Unity Editor compile or player build has yet been verified. A CC0 dairy-cattle source with three LODs and four published animations remains breed-unassigned. Blender 5.3.0 has executed successfully; all three FBX files are generated and committed, with matching skeletons, normalized pivots, bounds within 5 cm, and triangle counts matching source metadata. Unity Editor import, LODGroup/Animator Controller generation, runtime animation and visual review remain open. The Editor builder now validates the saved prefab after reload; the inspection panel exposes presentation-only Idle/Graze/Walk/Trot preview controls for rigged actors, but neither Editor execution nor play-mode visuals have been verified in CI. Runtime SQLite wiring covers the clock, permanent animal IDs, feed workbench/inventory/settlement, cash HUD, prototype barn placements, named save-slot/scene-sidecar pairing, measured cattle milk, poultry egg, goat milk and sheep wool production workbenches with lot sales, the horse-training workbench with optional trainer assignment and recovery observations, and the Astra care workbench with persistent observation provenance and ranked queue snapshots. The 168-hour reporting window is not a biological threshold. Automated lactation and milking, all-state farm restoration, and realistic animal models remain incomplete.
- The evidence-backed growth reference register is documented in docs/biology/GROWTH_REFERENCE_COVERAGE.md. It covers all seven species at population level; the individual growth, feed, production, welfare, and reproduction runtime still needs completion and validation.
- The health primitives store observations, case state, diagnosis codes, and performed interventions. They do not diagnose disease, prescribe medicine, calculate doses, or define species vaccination schedules.
- Generic feed calculations and inventory exist, but no validated species-specific nutrient requirements or production-stage rations are shipped yet.
- Population-level growth references now cover all seven species; individual-level breed/sex/stage calibration, environmental modifiers, and runtime growth progression are still required.
- Mammalian gestation is kept separate from avian egg records. Individual bird egg and clutch lifecycle primitives plus profile-driven incubation duration resolution are implemented and tested; mating/fertilization, laying schedules, incubation profiles and sensor assessments, embryo inspection records, hatchling identity/genotype creation, and incubation batch foundations are implemented. Automatic embryo-stage progression, time-weighted exposure estimation, equipment fault simulation, and fully automated batch-wide hatch scheduling remain incomplete.
- Seven independent species profiles now include sourced average gestation/incubation reference values (NMSU Extension and MSD Veterinary Manual). These are starter reference averages, not breed-specific or climate-adjusted values; reproductive gameplay still needs review, uncertainty ranges, breed validation, and biological tests.\n- Farm cash ledger records categorized income and expenses and prevents overspending; debt schedules, assets, market pricing, and full economy simulation remain incomplete.\n- A Unity 6 project scaffold and initial 3D farm blockout now exist, but Unity Editor compilation, playtesting, a distributable player build, and production-ready 3D assets are not yet verified. SQLite adapters for animal identity, events, world-clock snapshots, feed stock, farm finance, individual production, condition, health observations, genotype loci, genetic evaluations, horse career, building blueprints, and current ownership have round-trip/integrity tests. SQLite backup/restore and named save slots pass full database round-trip tests. Production lot stock and sales are linked to farm finance transactionally. Placed building instances and state/maintenance history are persisted and verified. Staff contracts and accrued daily payroll now settle into farm finance atomically, with all-or-nothing insufficient-funds behavior. Staff can be assigned to a single active task with optional species and operational-building targets; the assignment lifecycle is auditable and exposes a skill efficiency multiplier. The migration runner applies immutable versioned migrations with SHA-256 checksums. Unity Core, Species, and Persistence now target .NET Standard 2.1-compatible assemblies; a Unity 6 scaffold exists, but Unity Editor verification, native SQLite provider integration, final art, and complete farm-state orchestration remain open.

## Completion standard
No milestone is called finished solely because its design document exists. Each must have implemented source, tests where applicable, and documented limitations. Unity playability and production-ready 3D assets require separate verified builds and content reviews.


### Presentation integration follow-up

- [x] Connect successful feed-record events to the matching persistent animal's Graze animation state (presentation-only).
- [ ] Verify the event-to-animation bridge in Unity Editor Play Mode with imported cattle assets.
- [ ] Replace manual preview-only locomotion with authored, simulation-driven activity scheduling after domain activity events and movement/navigation are available.


### Horse training presentation follow-up

- [x] Publish successful persisted horse-training sessions by the captured permanent Horse AnimalId and route the status to the matching selected actor.
- [x] Keep training-session records separate from inferred gait animation; no movement animation is triggered without measured/observed activity evidence.
- [ ] Verify the horse-training event bridge in Unity Editor Play Mode with the final horse rig and authored animation controller.


### Prototype save/load integrity follow-up

- [x] Validate the complete scene sidecar before restoring SQLite or destroying/recreating scene actors.
- [x] Reject unsupported species, duplicate prototype IDs, duplicate permanent AnimalIds, non-finite transforms, invalid rotations, and malformed building snapshots.
- [ ] Exercise corrupt-sidecar and restore-failure recovery in Unity Editor Play Mode.


### Prototype sidecar identity follow-up
- Scene snapshots now store the actor's sex code alongside species and permanent AnimalId. This prevents a restored rooster/drake from being reconstructed as sex-unknown and then being assigned a different permanent identity.
- Schema-2 sidecars are upgraded with sex left unknown, preserving legacy AnimalIds without inventing biological facts. Unity Editor Play Mode round-trip remains a verification gate.


### Save/restore concurrency guard
- Farm save and load operations now share an explicit in-progress guard. The prototype disables the save/load controls while either operation is active and rejects overlapping calls.
- Periodic world-clock persistence is suspended during the operation and its elapsed accumulator is reset after completion, preventing an autosave from racing with a snapshot or immediately overwriting a restored clock.
- Static CI verifies the guard; Unity Editor Play Mode interruption testing remains pending.


### Farm persistence concurrency milestone (2026-12-23)
- Shared per-database operation coordination is implemented and integrated into named SQLite save-slot save/restore plus the active feed, registration, breeding/birth, avian production/hatchery, measured poultry condition observations, horse training/staff, genetics, and Astra care write workflows.
- Save/restore waits for active mutation leases to drain; queued exclusive operations prevent new guarded mutations from starting.
- Domain CI and integration tests pass. This milestone does not establish universal coverage of all current/future persistence writes. Continue auditing store/workbench write paths and keep every new durable mutation inside a lease.
- Unity Editor Play Mode stress and interruption testing remain a separate release gate.


### Full Unity save/restore operation scope (2026-12-23)
- The Unity bootstrap now holds one exclusive operation lease from before the SQLite snapshot until the scene sidecar is paired, and from before database restore through actor/building reconstruction and workbench refresh.
- Measured milk recording, milk-lot sales, and purchased barn placement join the guarded mutation workflows.
- Save-slot standalone APIs remain coordinated; explicit under-existing-lease APIs support whole-scene orchestration without attempting nested exclusive acquisition.
- Remaining persistence write paths still require ongoing audit; Unity Editor Play Mode stress/interruption verification remains open.


### Save-slot lifecycle operations
- Save, restore, and delete all use the exclusive farm-operation coordinator.
- Read-only slot listing remains available for UI/metadata inspection; destructive deletion waits for active farm mutations and other exclusive operations.


### Rendering foundation: Unity 6 + URP
- Add the Unity 6-compatible URP 17.0.3 package and an idempotent Editor setup path for renderer/pipeline assets and all quality levels.
- Gate cattle prefab generation on URP being active for the current quality level.
- Next: validate FBX material extraction/texture assignment in Unity, then inspect the cattle prefab under real URP lighting and shadows. Unity Editor execution remains an external verification gate.


### Cattle PBR -> Unity URP material bridge
- Convert FBX-imported material slots into dedicated URP/Lit assets while copying base-colour and normal textures plus available scalar/maps.
- Gate the saved prefab on all LOD base-colour textures and a hero LOD0 normal map.
- Next: run the licensed Unity Editor batch-mode builder and inspect the actual URP-lit cattle prefab under farm lighting. This runtime gate remains pending.


### URP cattle look-development scene
- Build a dedicated Unity scene that instantiates the production cattle prefab under neutral PBR lighting, reflection probe, and a close-up review camera.
- Use it to verify actual FBX-to-URP material transfer and shadow response before moving to full farm environment art.
- The scene builder is committed as an Editor workflow; it still needs a licensed Unity Editor run and visual review.


### Single-command Unity Editor acceptance gate
- A unified batch validator now builds the cattle prefab and URP lookdev scene in one Editor process, then checks the three LODs, URP/Lit material maps, hero normal map, scene lighting/camera/probe, and saved scene.
- Next external gate: run the documented Unity 6000.0.0f1 batch command, then visually review the lookdev scene and test Idle/Graze/Walk/Trot in Play Mode.


### SQLite low-level connection barrier
- Add a connection registry and exclusive database-access lease beneath FarmPersistenceCoordinator.
- Save/restore backup service now drains every open application connection and blocks new ones while the snapshot/restore transaction is performed.
- Continue auditing workbench mutations so operations cannot queue stale writes before opening their SQLite connection.


### Remaining Unity persistence mutation audit
- The final uncovered runtime write was scene-animal identity registration during scene startup/restore.
- Startup and ordinary registration now acquire mutation leases; restore-time registration requires the exact active exclusive lease.
- Continue checking new workbench/write paths against the shared operation coordinator.


### Cattle vertical-slice validation hardening
- Tighten LOD validation so source skeletons imported with lower-detail FBXs cannot accidentally satisfy the hero-bone check.
- Check bind-pose/bone cardinality, descending LOD thresholds, single Animator, and the four required controller states.
- Run the unified validator in Unity Editor before declaring the vertical slice accepted.


### Cattle animation acceptance
- Extend the Editor validator to inspect actual state motion assignments, clip duration, loop settings, root-motion mode, and animated LOD cross-fades.
- Next: verify animation playback and transition quality in Play Mode after running the Unity Editor batch validation.


### Cattle LOD skinning correction
- Rebind lower-detail meshes to the hero skeleton and regenerate bind-pose matrices against the final renderer transform.
- Persist generated rebound meshes as Unity assets so the prefab does not rely on transient in-memory Mesh objects.
- Validate every bind-pose matrix in the Editor batch gate, then visually test LOD cross-fades in Play Mode.


### Event-driven animal presentation cues
- Recorded events should trigger bounded visual feedback rather than leave an animal stuck in an activity animation indefinitely.
- Keep cue duration separate from biological simulation time and expose persistent activities only when supported by actual simulation state.
- Verify cue interruption and reset behaviour in Unity Play Mode.


### Cattle lookdev render acceptance
- Validate the saved look-development scene's camera, lighting roles, shadows, realtime reflection probe, and ground shader settings.
- Follow source-level checks with a real Unity Editor render, close-up material review, and runtime LOD inspection.


### Cattle animation transition verification
- Validate the Activity parameter type and exact transition mapping for Idle/Graze/Walk/Trot.
- Ensure transitions are responsive and do not depend on clip exit time or transition to self.
- Confirm actual blend quality and event-driven state changes in Unity Play Mode.


### Cattle interaction geometry
- Validate the production prefab's vertical interaction capsule and finite positive dimensions.
- Validate LOD reference size and center so distance-based LOD selection is not driven by invalid bounds.
- Follow static checks with in-scene collider gizmo review and close/far camera testing in Unity Play Mode.


### Cattle interaction collider coverage
- Generate the interaction capsule from the visible cattle bounds with full horizontal half-extent coverage.
- Reject prefabs whose collider world bounds fail to cover any visible LOD bounds.
- Verify actual selection volume and click interaction in Unity Editor Play Mode.


### Runtime visual resource lifecycle
- Ensure temporary selection marker materials are explicitly released with their owning animal actor.
- Profile repeated animal spawn/despawn cycles in Unity Play Mode to check native material counts and memory stability.
