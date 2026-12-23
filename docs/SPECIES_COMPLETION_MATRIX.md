# Species Completion Matrix

Last updated: 2026-12-23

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

A research-only dietary nutrient-density catalog now adds 13 scoped references for chicken (2 tropical/subtropical broiler phases), domestic duck (starter/grower/rearer/layer), and pig (7 USDA NRCS grower-finisher body-weight bands). Energy systems and nutrient bases are preserved explicitly (including ME vs NE, available vs total phosphorus, and total vs standardized-ileal-digestible lysine). These are diet-composition references, not daily intake requirements, and all remain reviewStatus=research; none is approved for gameplay. Chicken layer requirements, local Indonesian genotype validation, and broader stage coverage remain open.

A shared flexible housing/construction system now supports default, modified, and freeform blueprints; capacity and welfare compliance are parameter-driven (area, feeder, water, ventilation, bedding, shade), and material/labor/design/complexity costs are paid through the farm ledger. Animal sales now settle both farm cash ledgers and transfer ownership in a separate ownership history. A traceable animal-market valuation engine applies time-bounded, region/breed/species-specific observed quotes (per head or measured liveweight) plus explicit auditable premiums/discounts; it deliberately does not invent market prices. Horse race results can now be recorded as an append-only career ledger and summarized per individual without conflating genetic aptitude, projected speed, and official results. Species-specific welfare thresholds still require evidence-backed profiles.

A sourced starter breed catalogue now covers all seven species (51 sourced breed/line entries). It records production-purpose tags and provenance; unsupported origin regions are left unknown rather than guessed. The starter catalogue includes sourced Indonesian local lines such as Bali cattle, KUB chicken, Peranakan Etawah and Sapera goats, Garut sheep, Alabio/Mojosari ducks and directional AM/MA cross lines, local pigs, and Sumbawa horses. New-animal registration validates species/breed against this catalogue before assigning a permanent ID. A separate visual descriptor catalogue now supplies 18 source-backed phenotype profiles for procedural rendering/artist reference; missing breed visual details remain explicitly absent. An animal visual resolver connects breed identity to this descriptor set and leaves unsupported breeds without fabricated phenotype data. This is still not a complete breed-specific genetic/phenotype database.

| Species | Current implemented foundations | Status |
|---|---|---|
| Cattle | Shared genetics, pedigree, breeding eligibility, individual condition/growth/feed/health/production primitives; separate sourced beef and dairy reference profiles composed into the default cattle registry; beef gestation runtime adapter, replacement-heifer mature-weight readiness, postpartum first-estrus reference-window assessment, and estrous-cycle timing assessment from recorded observations; dairy dry-period planning assessment against the sourced 45–60 day reference; separate beef 1–9 and dairy 1–5 body-condition assessments with scoped calving/lactation targets; three regional empirical Bali-cattle growth curves (Bali, NTT, South Sulawesi); mammalian birth/offspring genotype workflow with profile-configured postpartum recovery ledger and breeding gate; parity-aware dairy lactation-stage assessment; measured milk and carcass recording with individual cow and lot traceability, plus parity-specific Holstein yield benchmarks from large US datasets, including exact day-15/peak means and 50-day test-day intervals. These are comparison references, not Indonesian herd targets; other local breed curves and sex-specific validation remain open. Production-stage rations, calving complications, neonatal condition, and full herd management remain open. | IN PROGRESS |
| Chicken | Individual egg lifecycle, laying schedule, mating/fertilization, incubation profiles, batch telemetry, hatchling identity/genotype inheritance; sourced commercial/backyard laying-age references, configurable layer-profile factories, broiler processing benchmarks, profile-driven broiler market-window assessment, sourced laying-photoperiod assessment, KUB-1 first-lay benchmark (20–22 weeks, 1.2–1.5 kg first-lay body weight, 36–45 g first egg), measured flock hen-day production assessment from individual egg records and observed hen-days against the sourced 44–70% reference, and measured carcass processing records. Full breed/strain laying curves, full broiler growth curves, feed/health/housing/economy, and Unity integration remain open. Research-only FAO tropical/subtropical broiler diet-density references are now catalogued for starter and finisher; they are not gameplay defaults. | IN PROGRESS |
| Goat | Shared genetics/pedigree and mammalian birth foundation; sourced 148–152 day gestation range, species-specific runtime gestation adapter, postpartum recovery gate, evidence-scoped parameters, age-band growth benchmarks for Kacang goats (sex-specific birth/weaning) and female Peranakan Etawah, and kidding-date- and lactation-number-validated measured milk recording for female goats, stage-specific hands-on BCS assessment for does and bucks (pre-breeding and pre-kidding targets), Sapera CSN1S1 milk-component marker association assessment (two loci, 65-doe peer-reviewed study; qualitative interpretation only, no milk-volume prediction), Sapera daily milk-yield comparison from structured morning+noon records against the 65-doe study's observed 500–2,350 ml/day range (descriptive, not a target), and measured carcass processing with lot traceability. Breed-specific milk curves, meat/fiber production, growth, nutrition, health, and economy remain open. | IN PROGRESS |
| Sheep | Shared genetics/pedigree and mammalian birth foundation; distinct meat-sheep (144–147 day) and wool-sheep (148–151 day) gestation references, runtime selection by production type, postpartum recovery gate, evidence-scoped parameters, Garut sheep measured growth benchmarks at 6/9/12 months, and measured fleece and carcass recording by individual sheep with lot traceability; stage-specific hands-on BCS assessment for ewes and rams (pre-breeding and pre-lambing targets). Breed growth, wool yield/quality curves, meat/milk production, nutrition, health, and economy remain open. | IN PROGRESS |
| Pig | Shared genetics/pedigree and mammalian birth foundation; sourced ~114-day gestation, gestation-stage assessment, gilt/estrous reference parameters, postpartum recovery gate, and individual piglet litter records for measured birth weights, genetic/nursing dam identity, colostrum events, cross-fostering, survival outcomes, stage-specific sow BCS assessment at breeding, mid-gestation and pre-farrowing, and measured carcass processing. Stillbirth/complication biology, fostering capacity, breed growth, health, housing, and pork economy remain open. Research-only USDA NRCS grower-finisher diet-density references now cover seven body-weight bands; they are not gameplay defaults. | IN PROGRESS |
| Domestic duck | Individual egg lifecycle, laying schedule, mating/fertilization, common-duck and Muscovy incubation durations, batch telemetry, hatchling identity/genotype inheritance, and configurable duck laying-profile factory, peer-reviewed first-lay benchmarks for Alabio (AA), Mojosari (MM), and direction-specific reciprocal crosses AM/MA (including age, first-egg weight, body weight at first lay, and three-month egg output), and measured carcass processing. Other duck lines' laying onset/interval data, full laying curves, breed growth, health, housing, and economy remain open. Research-only KAU duck diet-density references now cover starter, grower, rearer, and layer diets; they are not gameplay defaults. | IN PROGRESS |
| Horse | Shared genetics/pedigree and mammalian birth foundation; sourced equine gestation and forage references, Henneke 1–9 body-condition assessment with separate general-adult (5–6) and endurance/flat-racing (4–5) reference bands, postpartum recovery gate, dry-matter forage assessment; Thoroughbred MSTN distance-aptitude interpretation, race-entry readiness gate, deterministic race event ranking from supplied projected speeds, configurable purse payouts integrated with the farm cash ledger, and append-only career race records with starts/wins/top-three/earnings/best-time summaries. Append-only SQLite training-session history with intensity, duration, distance, measured heart-rate fields and period workload summaries; trainer work is atomically linked to `horse_training` staff assignments with assignment-window, elapsed-capacity, overlap, and historical skill/efficiency audit. A Unity prototype workbench supports selected-horse session recording, optional trainer hire/assignment, post-session heart-rate/respiration observations, and descriptive current-vs-previous seven-day simulation workload summaries. Comparisons are reporting aids only; no medical diagnosis, injury score, or automatic fitness score is inferred. Adaptive training progression, fatigue/injury/recovery modeling, speed prediction, horse-market valuation, breed catalogue depth, and Unity Editor/runtime verification remain open. | IN PROGRESS |

## Explicit non-completion notes

- No species currently passes all completion gates.
- Beef and dairy cattle now have separate starter reference profiles. Neither is a complete breed-specific production model; actual dairy milk-yield curves, breed-specific yield parameters, and production-stage feed requirements remain unimplemented.
- Chicken and duck hatchery foundations are not yet a complete poultry production business simulation.
- Goat, sheep, pig, and horse still need species-specific biological and production modules.
- Horse racing is a required species-specific gate.
- No Unity scenes or playable vertical slice have been committed; integration gate 12 is therefore open for every species.
- Visual blockout assets are separate from the repository and are not production-ready animal assets.

## Work order

1. Complete cattle as the reference mammalian module, including beef/dairy distinction, production curves, calving recovery, and breed-specific nutrition.
2. Complete chicken and domestic duck production/hatchery integration, including laying/broiler curves and feed/health/economy.
3. Complete goat and sheep as separate ruminant modules; do not assume identical nutrition, fiber, reproduction, or production rules.
4. Complete pig reproduction, litter management, growth, and meat production.
5. Complete horse breeding, conformation, training, racing, and prize-market economy.
6. Integrate all seven species into Unity, save/load, UI, 3D presentation, and end-to-end gameplay tests.

Work may proceed across species where shared systems unblock it, but completion is assessed independently per species.
