# Avian Hatchery Workbench

Last reviewed: 2026-12-23

## Player workflow

1. Open the hatchery workbench from the farm HUD. It lists individual eggs across all farm clutches, newest first. A fresh prototype farm now starts with a visible female/male chicken pair and female/male duck pair so both species have a same-farm breeding sire available.
2. For a laid egg, choose a male of the same species and record fertilization/sire after a confirmed mating event. This is an explicit player-entered record; the game does not infer fertility from the mere presence of a male.
3. Alternatively, record an egg as infertile before incubation. The reason and lifecycle event remain in the permanent egg history.
4. Start incubation for a fertilized egg. The default durations are 504 hours for chicken and 672 hours for standard domestic duck. Muscovy duck eggs typically require about 35–37 days; enter a suitable value (for example 840 hours for 35 days) for a verified Muscovy line.
5. Record candling as viable or non-viable. A non-viable result moves the egg to Failed and prevents hatching.
6. At or after the due hour, hatch and register a new chick/duckling. New animal identity, birth time, parentage, farm ownership, and the egg's Hatched state are committed in one SQLite transaction.

The starter pairs are demo identities with known birth times at the beginning of the simulation. They make the breeding loop testable immediately; they are not a recommendation about the age or sex ratio of a commercial flock.

## Evidence-backed reference parameters

- Chicken: 21 days (504 hours) is the standard reference incubation period. Missouri Extension reports 21 days to 21 days 6 hours.
- Standard domestic duck: 28 days (672 hours); Cornell's Duck Research Laboratory gives 28 days for common ducks such as Pekins.
- Muscovy duck: about 35 days (840 hours) according to Cornell; Missouri Extension gives a 35–37 day range.
- Cornell recommends setting duck eggs within 1–3 days after laying for best results and reports reduced hatchability with longer storage. The UI warns when an egg is more than 72 hours old; this is a warning, not an automatic rejection.
- Cornell describes candling at about seven days after setting for duck eggs. The workbench permits a manual candling observation during incubation; it does not invent a viability result or force a single universal inspection hour.

## What this vertical slice does not simulate yet

The current workbench records lifecycle milestones and parentage. Fertilization is a player-confirmed event linked to a same-species male from the same farm; no mating probability or automatic breeding event is simulated yet. It does not yet simulate incubator temperature/humidity drift, automatic turning, ventilation, power outages, incubator capacity, brooder heat, chick feed consumption, or probabilistic hatch success. Those require a separate incubator equipment/operations subsystem and breed-specific settings. A successful hatch action is therefore a player-confirmed outcome, not a prediction that every fertilized egg will hatch.

## Persistence and integrity

- Farm-scoped clutch queries load each individual egg and its latest persisted lifecycle state.
- Restoring a persisted egg replays its lifecycle transitions through the domain model.
- A hatchling must have a known birth time equal to the hatch event, the same species as the egg, and the exact dam/sire recorded on that egg.
- Hatchling insertion, ownership registration, egg transition, and immutable lifecycle event are committed atomically. A failed constraint rolls back both the new animal and the egg transition.
- Egg fertility, incubation, candling, hatch, and failure history remains append-only through SQLite triggers.

## Sources

- University of Missouri Extension, *Small Flock Series: Incubation of Poultry*: https://extension.missouri.edu/publications/g8353
- Cornell University College of Veterinary Medicine, Duck Research Laboratory, *Hatching Duck Eggs*: https://www.vet.cornell.edu/animal-health-diagnostic-center/programs/duck-research-laboratory/hatching-duck-eggs
- Mississippi State University Extension, *The Avian Embryo*: https://extension.msstate.edu/publications/the-avian-embryo

## Verification boundary

Automated CI verifies domain tests, SQLite persistence and trigger behavior, Unity-compatible persistence build, and Unity scaffold wiring. Unity Editor compilation, live scene playtesting, visual QA, and a platform build remain separate checks.
