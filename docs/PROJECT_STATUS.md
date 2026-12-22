# Project Status — Core Foundation 0.1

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

## Repository contents in this increment

- Core simulation-time value type.
- Permanent animal identifier.
- Species code enumeration.
- Immutable animal identity model with parentage validation.
- Versioned domain event envelope.
- Species module interface.
- Initial SQLite schema draft.

## Not implemented or verified yet

- No Unity project or scenes have been committed.
- No C# compilation has been run.
- No SQLite migration has been executed against a database.
- No automated test suite has been run in this repository.
- No playable vertical slice exists yet.
- Animal blockout assets exist in a separate earlier package; they are not yet integrated here.
- Production-quality animal meshes, rigs, animations, and PBR materials are not complete.

## Engineering rules

- Treat this repository as the source of truth once implementation begins.
- Keep domain logic independent from UnityEngine wherever practical.
- Store simulation time as integer hours; use UTC timestamps only for real-world audit metadata.
- Use decimal for currency.
- Version simulation models and event payload schemas.
- Use deterministic, explicitly seeded random streams for breeding runs.
- Persist biological transitions and important economic events.
- Do not present draft code as compiled or production-ready.
