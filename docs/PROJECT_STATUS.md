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
- Avian clutch aggregate that groups eggs without collapsing their individual outcomes.
- Generic feed/ration and feed-inventory primitives.
- Growth curve interpolation and individual condition snapshots.
- Health observations, case lifecycle, and intervention records.
- Individual production records and per-animal output ledger.
- Sourced starter reproductive-duration references for all seven species.
- Single-currency cash ledger with categorized income/expenses, duplicate-reference protection, and overspend rejection.

## Latest verified CI

- GitHub Actions run: 51103722385.
- .NET build: passed.
- Automated tests: 71 passed, 0 failed.
- Test run is tied to the latest repository commit at the time of verification.

## Not implemented or verified yet

- No Unity project or scenes have been committed.
- No SQLite migration has been executed against a database; the adapter remains unimplemented.
- No playable vertical slice exists yet.
- Animal blockout assets exist in a separate earlier package; they are not yet integrated here.
- Production-quality animal meshes, rigs, animations, and PBR materials are not complete.
- Individual egg records, clutch grouping, profile-driven chicken/duck/Muscovy incubation duration, per-bird condition-gated laying schedules, and traceable egg production records are implemented. Mating exposure records and deterministic egg fertilization assessment are implemented and covered by automated tests. Incubation equipment/environment, embryo development progression, and automatic chick/duckling creation are not integrated.
- Mammalian birth workflow and species-specific recovery/cooldown integration remain incomplete.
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
