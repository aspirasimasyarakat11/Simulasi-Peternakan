# Avian Hatchery Workbench

Last reviewed: 2026-12-23

## Player workflow

1. Select a known-age female chicken or domestic duck in the 3D farm.
2. Select a known-age male of the same species and record a mating exposure. A fresh prototype farm includes visible starter hen/rooster and duck/drake pairs.
3. Select an egg laid by that dam and assess fertility from the recorded mating history. The simulation uses a configurable sperm-storage window (default 168 hours) and fertility probability (default 85%). These are gameplay parameters, not universal biological constants or guarantees.
4. Start incubation using the species profile. Chicken uses 21 days; standard domestic duck uses 28 days; Muscovy duck uses 35 days.
5. Record candling as a manual viable/non-viable observation. A non-viable result prevents hatchling creation.
6. Enter marker genotypes for both parents if they do not already have immutable genotype records. Format each row as `locus|maternal allele|paternal allele`. Parent marker schemas must match.
7. At or after the incubation due hour, hatch and register the offspring. The offspring receives a permanent animal ID, exact dam/sire parentage, known birth time, inherited allele pairs, and a scene visual.

## Evidence-backed incubation parameters

- Chicken: approximately 21 days (504 hours). University of Missouri Extension reports 21 days to 21 days 6 hours; Mississippi State Extension also lists 21 days.
- Common domestic ducks: approximately 28 days (672 hours). Cornell's Duck Research Laboratory gives 28 days for common ducks such as Pekins.
- Muscovy ducks: approximately 35 days (840 hours), with published references giving a 35–37 day range.
- Cornell recommends setting duck eggs within 1–3 days after laying for best results and reports reduced hatchability with longer storage. This is husbandry guidance, not a hard eligibility cutoff in the game.
- Cornell describes candling at about seven days after setting for duck eggs. Candling in the prototype is a player-entered observation; it is not an image-based diagnosis.

## Genetics and breeding integrity

- Mating exposures are immutable farm-scoped records. Fertility assessment uses those records and a deterministic seed so the same egg/world seed reproduces the same simulation result.
- Marker genotypes are player-entered allele pairs and are immutable once saved. Offspring inherit one allele from each parent at every matching locus using the seeded inheritance engine.
- These marker loci do not affect appearance, production, health, or performance yet. Trait effects must wait for validated species/breed-specific marker-to-trait evidence.
- Cross-breed offspring registration is currently blocked until the breed registry supports explicit crossbred identities. The hatch workflow requires both parents to share the same registered breed.
- Hatchling sex remains Unknown. A separate validated sexing observation is required before the individual can enter sex-dependent systems.

## What this vertical slice does not simulate yet

The current workbench records mating, fertility assessment, incubation dates, candling, genotype inheritance, and hatchling registration. It does not yet simulate incubator temperature/humidity drift, automatic turning, ventilation, power outages, incubator capacity, embryo survival probabilities after setting, brooder heat, chick feed consumption, or automatic sexing. Hatching is a player-confirmed action after the due time and a non-negative viability observation, not a guarantee that every fertilized egg will hatch.

## Atomic persistence

Hatchling registration is one SQLite transaction:
- insert the new animal identity and current-farm ownership;
- insert every inherited genotype locus;
- update the source egg to Hatched and append its immutable lifecycle event.

A failed animal, ownership, genotype, or egg write rolls back all three parts. The hatchling identity must match the egg's dam, sire, species, farm, and hatch hour.

## Sources

- University of Missouri Extension, *Small Flock Series: Incubation of Poultry*: https://extension.missouri.edu/publications/g8353
- Cornell University College of Veterinary Medicine, Duck Research Laboratory, *Hatching Duck Eggs*: https://www.vet.cornell.edu/animal-health-diagnostic-center/programs/duck-research-laboratory/hatching-duck-eggs
- Mississippi State University Extension, *The Avian Embryo*: https://extension.msstate.edu/publications/the-avian-embryo

## Verification boundary

Automated CI verifies domain inheritance tests, SQLite persistence/rollback and trigger behavior, schema validation, Unity-compatible persistence build, and Unity scaffold wiring. Unity Editor compilation, live scene playtesting, visual QA, and platform builds remain separate checks.
