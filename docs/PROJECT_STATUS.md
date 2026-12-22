# Project Status — Domain Foundation 0.2

Last updated: 2026-12-22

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
- Configurable mammalian/avian reproductive-cycle aggregate and species reproductive profile infrastructure.
- Individual avian egg lifecycle: parentage, fertility decision, incubation, candling/embryo viability, hatch/failure outcome.
- Evidence-backed, separately configurable chicken and common-duck incubation profiles; incubator telemetry records and environment-envelope assessment (temperature, relative humidity, ventilation presence, turning frequency).
- Incubation batch orchestration primitives: configurable capacity, unique tray positions, egg-to-batch traceability, sensor-reading history, timestamp-validated embryo inspection records, chronological telemetry enforcement, and sample-based deviation summaries. The summary counts recorded samples and deviation types; it does not estimate unobserved exposure duration.
- Avian hatchling creation service: creates permanent chick/duckling identity, links dam/sire and source egg, and inherits the parent's diploid loci through the existing injectable inheritance engine. Sex remains Unknown until separately established.
- Avian clutch aggregate that groups eggs without collapsing their individual outcomes.
- Generic feed/ration and feed-inventory primitives.
- Growth curve interpolation and individual condition snapshots.
- Health observations, case lifecycle, and intervention records.
- Individual production records and per-animal output ledger.
- Sourced starter reproductive-duration references for all seven species.
- Single-currency cash ledger with categorized income/expenses, duplicate-reference protection, and overspend rejection.

## Latest verified CI

- Earlier verified GitHub Actions run: 51103722385 — .NET build passed; 71 tests passed, 0 failed.
- Incubation profile/assessment CI passed in runs 51104705453, 51104716386, 51104729311, 51104743414, 51104783445, and 51104795602. Hatchery batch and hatchling-creation foundations passed CI in runs 51105705229 and 51105747604. The latest telemetry-summary and chronological-reading commits are newer and require CI verification.

## Not implemented or verified yet

- No Unity project or scenes have been committed.
- No SQLite migration has been executed against a database; the adapter remains unimplemented.
- No playable vertical slice exists yet.
- Animal blockout assets exist in a separate earlier package; they are not yet integrated here.
- Production-quality animal meshes, rigs, animations, and PBR materials are not complete.
- Individual egg records, clutch grouping, profile-driven chicken/duck/Muscovy incubation duration, per-bird condition-gated laying schedules, traceable egg production records, mating exposure, deterministic fertilization, incubation profiles, telemetry assessment, batch grouping, embryo inspection, sample-based deviation summaries, hatchling identity/genotype creation, physical incubator state, power interruption/recovery coordination, rated-load energy estimation, and incremental electricity billing are implemented. CI run 51108158070 passed for incremental electricity billing; run 51107130591 passed for incubation-run coordination. The batch summary intentionally does not infer exposure duration between sensor readings. Generator/fuel integration, validated embryo-stage reference timelines, automated batch-wide event scheduling, and breed-specific incubation protocols remain incomplete.
- Mammalian birth workflow now creates individually identified offspring, links dam/sire, inherits genotype loci, and completes the gestation record only after successful offspring creation. This is covered by CI run 51108350213. Cattle has an evidence-seeded beef-herd reproductive profile (gestation, estrous cycle, postpartum first-estrus reference, and heifer target-weight range), a runtime gestation-profile adapter, and a weight-based beef-heifer readiness assessment. CI runs 51108651249 and 51109327214 passed the beef profile/readiness and runtime adapter tests. A separate sourced dairy reference profile now records conventional lactation length, parity-specific peak windows, stage boundaries, and dry-period range; a dairy lactation-stage assessment engine uses those profile values without inventing milk yield. The dairy profile and stage engine are awaiting the latest Actions results. Actual breed/parity-specific milk-yield curves, production-stage feed requirements, postpartum recovery/cooldown integration, calving difficulty, and neonatal condition remain incomplete.
- The cash ledger is not yet a full economy: debt schedules, asset valuation, market pricing, budgets, and long-term money sinks remain incomplete.

## Engineering rules

- Treat this repository as the source of truth once implementation begins.
- Keep domain logic independent from UnityEngine wherever practical.
- Store simulation time as integer hours; use UTC timestamps only for real-world audit metadata.
- Use decimal for currency.
- Version simulation models and event payload schemas.
- Use deterministic, explicitly seeded random streams for breeding runs.
- Persist biological transitions and important economic events.
- Do not present draft code as compiled or production-ready.
