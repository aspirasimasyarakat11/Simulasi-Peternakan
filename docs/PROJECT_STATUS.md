# Project Status — Domain Foundation 0.2

Last updated: 2026-12-23 (SQLite persistence foundation and lineage constraints added)

## Confirmed project decisions

- Project name: Livestock Dynasty.
- Initial platform target: PC.
- Engine direction: Unity 6 LTS + URP.
- Playable species scope: cattle, chicken, goat, sheep, pig, domestic duck, horse.
- Bees and fish are deferred.
- Every animal is an individually tracked entity with a permanent ID, lineage, genetics, phenotype, condition, and event history.
- Reference/scientific data (LMD) is separated from player-world save data.
- Default building templates, modified templates, and free construction are all supported design requirements.
- Construction modifications incur costs based on materials, labor, complexity, and site preparation.
- Economy must provide meaningful long-term uses for money.

## Implemented domain foundations

- Core simulation time, permanent animal identity, lifecycle, event envelope, and species module registry.
- Genetic evaluation, deterministic inheritance foundation, pedigree analysis, and breeding eligibility checks.
- Configurable mammalian/avian reproductive-cycle aggregate and species reproductive profile infrastructure; postpartum recovery ledger can be recorded after successful mammalian birth and enforced at the next breeding gate.
- Individual avian egg lifecycle: parentage, fertility decision, incubation, candling/embryo viability, hatch/failure outcome.
- Evidence-backed, separately configurable chicken and common-duck incubation profiles; incubator telemetry records and environment-envelope assessment (temperature, relative humidity, ventilation presence, turning frequency).
- Incubation batch orchestration primitives: configurable capacity, unique tray positions, egg-to-batch traceability, sensor-reading history, timestamp-validated embryo inspection records, chronological telemetry enforcement, and sample-based deviation summaries. The summary counts recorded samples and deviation types; it does not estimate unobserved exposure duration.
- Avian hatchling creation service: creates permanent chick/duckling identity, links dam/sire and source egg, and inherits the parent's diploid loci through the existing injectable inheritance engine. Sex remains Unknown until separately established.
- Avian clutch aggregate that groups eggs without collapsing their individual outcomes.
- Generic feed/ration and feed-inventory primitives.
- Growth curve interpolation and individual condition snapshots.
- Health observations, case lifecycle, and intervention records.
- Individual production records and per-animal output ledger.
- Measured carcass-processing service for cattle, chicken, goat, sheep, pig, and duck; records carcass weight/lot/dressing percentage and closes the individual lifecycle. No dressing percentage defaults are invented.
- Sourced starter reproductive-duration references for all seven species.
- Sourced starter breed/line catalogue covering all seven species (48 initial entries) with production-purpose tags and provenance; unsupported origin data is explicitly unknown.
- Animal registration service validates species/breed against the sourced catalogue before creating a permanent individual identity.
- A separate source-backed visual descriptor catalogue contains 18 breed phenotype records (coat/pattern/body/distinctive features) for procedural-rendering and art-reference use; an animal visual resolver connects registered breed identity to those descriptors and returns no fabricated profile when evidence is missing.
- Single-currency cash ledger with categorized income/expenses, duplicate-reference protection, and overspend rejection.
- Animal ownership ledger separates immutable identity from current farm ownership; animal sale service settles buyer/seller cash ledgers, transfers ownership with chronological and sufficient-funds validation, and can mark the animal lifecycle as Sold.
- Flexible housing construction foundation: default-template/modified-template/freeform blueprint modes, configurable species welfare compliance (floor area, feeder access, water points, ventilation, bedding, shade), safe-capacity calculation, material/labor/design/complexity cost breakdown, and construction spending through the farm cash ledger. Housing thresholds require source metadata and population scope; species-specific numeric standards remain unseeded until validated reference profiles are added.\n- Animal market valuation accepts only time-bounded observed quotes scoped to species, breed, and market region; valuation supports per-head or measured-liveweight units and auditable named premiums/discounts, without inventing market prices.\n- Horse career ledger stores append-only official race results and derives starts, wins, top-three finishes, prize earnings, and best recorded time.\n- Animal event journal sequences append-only domain events per aggregate and delegates atomic optimistic-concurrency enforcement to the event store.
- SQLite persistence project (`LD.Persistence`) implements animal identity/lineage repository, append-only event store with aggregate sequence checks, world-clock snapshot storage, atomic per-farm feed stock receipt/consumption, append-only farm cash ledger, traceable individual animal production records and unit-safe farm summaries, immutable animal condition snapshots and clinical sign observations, inherited genotype and timestamped genetic evaluation persistence, official horse career results, farm-owned building blueprint libraries, and separate current animal ownership with immutable transfer history. Migrations 0002–0009 add feed stock, finance transactions, production, health history, genetics, horse career results, building blueprints/cost lines, and current ownership/transfer history. Ownership transfers atomically validate seller, buyer, chronology, and globally unique references while leaving original animal identity facts unchanged; production, health, and race records validate current ownership. Building blueprint persistence retains default/modified/freeform mode, welfare-related dimensions, capacity, complexity/design fees, and detailed material/labor estimates. A SQLite online backup/restore service validates integrity and foreign keys before and after copying; round-trip tests restore finance, feed, production, health, horse career, blueprint, and ownership data into a new database. Database tests cover migration idempotency/immutability, animal parentage, event replay/read, optimistic sequence conflicts, clock restoration, atomic ration consumption, finance integrity, production aggregation, health history, genetics, horse career, construction design persistence, ownership transfers, atomic sale settlement, and backup/restore.
- SQLite schema CI validates all seven playable species, species-matched breed references, same-species parentage, dam/sire sex and age constraints, CHECK constraints, and event sequence uniqueness.

## Latest verified CI

- Latest verified GitHub Actions run #464 passed: Release build succeeded with 0 warnings and 0 errors; 205 tests passed, 0 failed, 0 skipped; SQLite schema validation passed for all seven species, lineage, feed stock, finance, immutable production, condition, health, genetics, horse career, building blueprints, and ownership history. Backup/restore round-trip also passed in the .NET test suite.
- Incubation profile/assessment CI passed in runs 51104705453, 51104716386, 51104729311, 51104743414, 51104783445, and 51104795602. Hatchery batch and hatchling-creation foundations passed CI in runs 51105705229 and 51105747604. The latest telemetry-summary and chronological-reading commits are newer and require CI verification.

## Not implemented or verified yet

- No Unity project or scenes have been committed.
- Initial SQLite schema and migrations 0002–0009 are exercised against a disposable in-memory database in CI. Animal/event/world-clock, feed, finance, individual production, condition, health observation, genotype, genetic evaluation, horse career, building blueprint, and current ownership/transfer persistence adapters are implemented. SQLite online backup/restore is tested across a second database file. Complete farm-state save slots/load orchestration and persistence for constructed building instances, workers, equipment, production processing/storage, and full Unity game state remain open.
- No playable vertical slice exists yet.
- Animal blockout assets exist in a separate earlier package; they are not yet integrated here.
- Production-quality animal meshes, rigs, animations, and PBR materials are not complete.
- Individual egg records, clutch grouping, profile-driven chicken/duck/Muscovy incubation duration, per-bird condition-gated laying schedules, traceable egg production records, mating exposure, deterministic fertilization, incubation profiles, telemetry assessment, batch grouping, embryo inspection, sample-based deviation summaries, hatchling identity/genotype creation, physical incubator state, power interruption/recovery coordination, rated-load energy estimation, and incremental electricity billing are implemented. CI run 51108158070 passed for incremental electricity billing; run 51107130591 passed for incubation-run coordination. The batch summary intentionally does not infer exposure duration between sensor readings. Generator/fuel integration, validated embryo-stage reference timelines, automated batch-wide event scheduling, and breed-specific incubation protocols remain incomplete.
- Mammalian birth workflow now creates individually identified offspring, links dam/sire, inherits genotype loci, and completes the gestation record only after successful offspring creation. This is covered by CI run 51108350213. Cattle now has separate evidence-seeded beef and dairy reference profiles composed into the default species registry. Beef includes gestation/estrous references, heifer mature-weight readiness, and a runtime gestation adapter; dairy includes conventional lactation length, parity-specific peak windows, phase boundaries, dry-period range, lactation-stage assessment, and individual measured-milk recording with traceable lots. CI run 51109327214 passed the beef runtime adapter; dairy milk recording passed CI run 51110009826 and the corrected lactation boundary test passed run 51110389993. Parity-specific Holstein milk-yield benchmarks from large US datasets are now available for descriptive comparison (day-15/peak means and 50-day test-day intervals); they are not treated as Indonesian herd targets. Local breed yield curves, production-stage rations, postpartum recovery, calving difficulty, and neonatal condition remain incomplete. Goat and sheep now have separate sourced gestation ranges and runtime adapters; sex-specific Kacang and age-band Peranakan Etawah growth benchmarks, Garut sheep growth benchmarks, female goat milk, and individual sheep fleece are recorded with evidence/lot traceability; sheep meat/wool types use distinct gestation ranges. CI run 51110692918 passed goat/sheep reproductive tests and run 51110680827 passed goat profile tests. Pig now has sourced gestation, estrous-cycle/gilt reference parameters, gestation-stage assessment, and individual litter/piglet records for birth weight, colostrum, cross-fostering, and survival outcomes; horse has sourced gestation/forage references plus Thoroughbred MSTN distance-aptitude and race-readiness foundations. Chicken has sourced incubation and commercial/backyard laying-onset references, configurable laying-profile factories, commercial broiler processing benchmarks, profile-driven broiler market-window assessment, and laying photoperiod assessment. Duck has separate common-duck/Muscovy incubation references plus configurable laying-profile factory. Horse now also has deterministic race ranking from supplied projected speeds and configurable prize payouts settled into the farm cash ledger. Horse forage assessment uses dry-matter inputs against sourced forage-share/roughage guidance. Pig, horse, chicken, duck, default-registry composition, horse race prize payout, and broiler market-window test suites passed their respective CI runs (51110706870, 51110628055, 51110608872, 51111263564, 51111237608, 51111181635, 51111286240). The all-species breed catalogue and its tests have been committed and are awaiting their current Actions runs. Latest tests for pig, horse, chicken, duck, and default-registry composition are still running.
- The cash ledger is not yet a full economy: debt schedules, operating budgets, long-term money sinks, processing/storage logistics, and regional market-data ingestion remain incomplete. Animal valuation now consumes observed quotes but does not create or forecast market prices.

## Engineering rules

- Treat this repository as the source of truth once implementation begins.
- Keep domain logic independent from UnityEngine wherever practical.
- Store simulation time as integer hours; use UTC timestamps only for real-world audit metadata.
- Use decimal for currency.
- Version simulation models and event payload schemas.
- Use deterministic, explicitly seeded random streams for breeding runs.
- Persist biological transitions and important economic events.
- Do not present draft code as compiled or production-ready.
