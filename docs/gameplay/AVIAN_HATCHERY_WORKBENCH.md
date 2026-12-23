# Avian Mating and Hatchery Workbench

Last reviewed: 2026-12-23

## Player workflow

1. Select a registered female chicken or domestic duck in the farm.
2. Choose a known-age male of the same species and record a mating exposure at the current simulation hour.
3. Select a laid egg and assess fertility using the dam's immutable mating history, a configurable sperm-storage window, and a configurable fertilization probability.
4. Move a confirmed fertilized egg into incubation. Chicken and common domestic duck duration comes from the species biology profiles; Muscovy ducks use the separate 35-day duration variant.
5. Record an explicit candling observation during the incubation window. A non-viable result transitions the egg to failed; a viable result remains incubating.
6. Enter matching player-defined marker loci for both parents if their genotypes are not yet recorded. At hatch time, the game inherits one allele from each parent per shared locus, registers the new individual, saves its genotype, and transitions the egg to hatched in one transaction.

## Persistence and integrity

- Migration 0028 adds farm-scoped, append-only avian mating exposure history.
- Both parents must be known-age, alive, same-species birds currently owned by the recording farm; the dam must be female and sire male.
- Mating records cannot be edited or deleted. A mating exposure must be chronological per dam.
- The egg store can list individual eggs by farm. Persisted lifecycle state is restored through a validated domain factory before fertility/incubation operations.
- Fertilization and incubation outcomes update the existing individual egg lifecycle row; database triggers append immutable lifecycle events.

## Configuration boundaries

- The workbench defaults to a 168-hour sperm-storage window and 85% fertilization probability. These are adjustable simulation inputs, not universal fertility constants or claims for every flock.
- The player explicitly records that mating occurred; the prototype does not simulate courtship, mating frequency, flock ratios, or natural mating behaviour yet.
- Known birth time is required, but breed-specific sexual-maturity thresholds and reproductive-readiness assessments are not yet enforced for mating.
- Candling viability is a player-entered observation, not an image classifier or veterinary diagnosis.
- Hatchling registration is exposed once both parent genotypes are recorded. The domain hatchling/genotype inheritance service exists, but completing a hatch requires recorded genotypes for both parents and a transaction that persists the new animal, genotype, and egg transition together.

## Biological references

- Chicken incubation: approximately 21 days; source details are maintained in `docs/research/AVIAN_INCUBATION_REFERENCE_DATA.md`.
- Common domestic duck incubation: approximately 28 days; Muscovy duck: approximately 35 days. These variants are kept separate.
- The cited operating ranges are species/line and equipment references, not guaranteed hatch outcomes. Incubation temperature, humidity, turning, lockdown, power interruptions, and maintenance need further player-facing management.

## Verification boundary

Automated CI validates .NET builds/tests, Unity-compatible persistence, SQLite migration constraints, and Unity scaffold wiring. It does not replace Unity Editor compilation, scene playtesting, incubation hardware simulation QA, or a platform build.
