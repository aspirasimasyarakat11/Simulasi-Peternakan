# Species Completion Matrix

Last updated: 2026-12-22

This file is the authoritative completion checklist for the seven playable species. A species is **DONE** only when its biological data, gameplay rules, automated tests, economy hooks, and visual data are integrated. Shared infrastructure does not count as a completed species module.

## Completion gates

A species must pass every applicable gate:

1. Breed/line catalog with provenance, regional variants, and explicit uncertainty.
2. Genotype schema, inheritance, heritable traits, pedigree, and selection objectives.
3. Breed/sex/age-specific phenotype and visual variation mapping.
4. Growth curves, mature size, body condition, and life-stage transitions.
5. Stage-specific feed and nutrient requirement profiles.
6. Health, welfare, disease-risk observations, treatment records, and husbandry schedules.
7. Species-correct reproduction, fertility, gestation/laying, birth/hatching, offspring identity, and recovery.
8. Species-specific production yield and quality, with individual traceability.
9. Housing, equipment, labor, handling, and welfare constraints.
10. Market pricing, operating costs, processing, and profitability.
11. Automated tests for biological boundaries, edge cases, and save/load-safe transitions.
12. Integration into the Unity gameplay loop and visual presentation.

Evidence policy: every numeric biological parameter used as a gameplay default must carry a source, population/breed scope, evidence grade, and review status. A reference average is not a breed constant. If evidence is insufficient, keep the parameter configurable and mark the feature BLOCKED BY EVIDENCE rather than inventing a value.

## Current status

| Species | Current implemented foundations | Status |
|---|---|---|
| Cattle | Shared genetics, pedigree, breeding eligibility, generic gestation cycle, individual condition/growth/feed/health/production primitives. Sourced beef-cattle reproductive reference profile, runtime gestation-profile adapter, heifer mature-weight readiness assessment, traceable mammalian birth/offspring genotype workflow, a separate sourced dairy lactation/dry-period reference profile, and a parity-aware dairy lactation-stage assessment engine added. | IN PROGRESS |
| Chicken | Individual egg lifecycle, laying schedule, mating/fertilization, incubation profiles, batch telemetry, hatchling identity and genotype inheritance. | IN PROGRESS |
| Goat | Shared genetics, pedigree, generic mammalian gestation, and common condition/feed/health/production primitives; starter gestation reference only. | IN PROGRESS |
| Sheep | Shared genetics, pedigree, generic mammalian gestation, and common condition/feed/health/production primitives; starter gestation reference only. | IN PROGRESS |
| Pig | Shared genetics, pedigree, generic mammalian gestation, and common condition/feed/health/production primitives; starter gestation reference only. | IN PROGRESS |
| Domestic duck | Individual egg lifecycle, laying schedule, mating/fertilization, common-duck and Muscovy incubation durations, batch telemetry, hatchling identity and genotype inheritance. | IN PROGRESS |
| Horse | Shared genetics, pedigree, generic mammalian gestation, and common condition/feed/health/production primitives; starter gestation reference only. Racing subsystem not implemented. | IN PROGRESS |

## Explicit non-completion notes

- No species currently passes all completion gates.
- Beef and dairy cattle now have separate starter reference profiles. Neither is a complete breed-specific production model; actual dairy milk-yield curves, breed-specific yield parameters, and production-stage feed requirements remain unimplemented.
- Chicken and duck hatchery foundations are not yet a complete poultry production business simulation.
- Goat, sheep, pig, and horse still need species-specific biological and production modules.
- Horse racing is a required species-specific gate.
- No Unity scenes or playable vertical slice have been committed; integration gate 12 is therefore open for every species.
- Visual blockout assets are separate from the repository and are not production-ready animal assets.

## Work order

1. Complete cattle as the reference mammalian module, including beef/dairy distinction and breed-specific evidence.
2. Complete chicken and domestic duck production/hatchery integration.
3. Complete goat and sheep as separate ruminant modules; do not assume identical nutrition, fiber, reproduction, or production rules.
4. Complete pig reproduction, litter management, growth, and meat production.
5. Complete horse breeding, conformation, training, racing, and prize-market economy.
6. Integrate all seven species into Unity, save/load, UI, 3D presentation, and end-to-end gameplay tests.

Work may proceed across species where shared systems unblock it, but completion is assessed independently per species.
