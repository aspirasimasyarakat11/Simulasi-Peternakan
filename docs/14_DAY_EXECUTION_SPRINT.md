# 14-Day Execution Sprint — Livestock Dynasty

Sprint window: 2026-12-23 through 2027-01-06 (calendar days)
Target: production-ready 3D pipeline and first cattle vertical slice, not a finished seven-species game.

## Operating rules

- Proceed autonomously through routine implementation and module decisions.
- Do not ask for approval after each module.
- Escalate only irreversible or direction-changing decisions, external spending/credentials, or a material change to the agreed product.
- A feature is complete only with implementation, tests, and integration evidence. A plan or source file alone is not completion.
- Work in small branches/PRs; do not force-push or silently rewrite main.
- Keep the project playable offline; language models remain optional.
- No invented biological constants. Mark evidence gaps explicitly.
- Do not claim Unity Editor verification unless an actual Editor import/play/build has been performed.

## Day-by-day gates

| Day | Focus | Exit evidence |
|---|---|---|
| 1 | Repository baseline, CI, migration and documentation reconciliation | Main SHA, workflow result, migration parity, current test count recorded |
| 2 | Unity integration and project-open validation | Unity Editor import/compile report or explicitly documented blocker |
| 3 | Asset pipeline specification and reference board | Scale, naming, topology, material, rig, animation, LOD conventions |
| 4 | Cattle blockout-to-production model | Mesh and silhouette review; no final-art claim before rig/material validation |
| 5 | Cattle rig and deformation | Tested skeleton and deformation checks |
| 6 | Cattle material and texture setup | PBR validation under multiple lighting conditions |
| 7 | Core cattle animation set | Idle, walk, turn, eat/drink clips integrated |
| 8 | Unity cattle integration | In-scene selection, animation, scale, bounds, performance checks |
| 9 | Cattle simulation-to-presentation bridge | Verified state drives presentation without Unity owning biological rules |
| 10 | Cattle gameplay loop | Inspect, feed, observe condition/production, persist and reload |
| 11 | Environment asset pipeline | Barn/pasture material and modular kit standards |
| 12 | Performance and quality pass | LOD, texture, batching/instancing and profiler evidence |
| 13 | Reusable species asset templates | Six additional species production specifications and rig differences |
| 14 | Release gate review | CI, Unity validation, known gaps, next production backlog |

## Parallel workstreams

- Simulation: finish farm-state load orchestration and highest-value species gaps.
- Unity: verify editor/runtime integration and remove blockout-only assumptions.
- Art pipeline: establish cattle quality bar, then reuse modular conventions for other species.
- Evidence: expand scoped references; keep research-only values out of gameplay defaults.
- Economy/operations: prioritize meaningful spend loops and atomic persistence.

## Completion definition for this sprint

**3D production ready** means the project has a documented, reproducible asset pipeline and at least one cattle vertical slice integrated into Unity with reviewed mesh, rig, materials, basic animations, and a simulation-driven interaction loop. It does not mean all seven species have final production assets or all gameplay systems are finished.

## Current baseline at sprint start

- Repository: `aspirasimasyarakat11/Simulasi-Peternakan`, default branch `main`.
- Main commit verified after Astra integration: `0f554d496ffb5bd98a081bd56a784a2adb186e47` (2026-12-23).
- PR #110 workflow run `51345193661` and PR #111 workflow run `51345722491` both completed with `success`; build, netstandard2.1 persistence build, automated tests, SQLite schema validation, and Unity scaffold validation passed. Main post-merge workflow run `51345902832` was queued at the last check.
- Main has 32 versioned SQLite migrations; Unity bootstrap now requires at least 32. Migration 0032 stores append-only Astra care assessments and normalized observation provenance.
- Exact automated test count is not restated without the workflow test log.
- Astra care is now connected end-to-end at the prototype layer: persisted observations are rehydrated with original IDs, explicit operator/domain assessment signals pass provenance checks, the deterministic queue ranks actions, and the resulting queue snapshot is persisted. This is not an autonomous diagnostic system.
- Unity project is a prototype/blockout. Unity Editor import/native SQLite runtime and PC player build are not yet verified.
- Seven playable species remain IN PROGRESS; none is complete under the species completion matrix.

## Risks and dependencies

- The 14-day target depends on access to a working Unity 6 Editor and actual visual inspection. A green static scaffold check is not equivalent to Editor compilation or playtesting.
- High-quality production animal assets require a real mesh/rig/material/animation authoring and review path. Do not represent a procedural placeholder as a finished realistic animal.
- This repository connector can commit text/source changes and inspect CI, but cannot itself prove visual quality in Unity.
