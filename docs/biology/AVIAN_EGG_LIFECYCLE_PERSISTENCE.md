# Avian Egg and Clutch Persistence

Last reviewed: 2026-12-23

## Scope

Migration 0026 persists individual chicken and domestic-duck eggs, their clutch grouping, current lifecycle state, and immutable lifecycle events. Migration 0028 adds farm-scoped immutable mating exposure history used by the player-facing fertility assessment. The domain layer supplies fertility probability and incubation duration as explicit profile inputs.

## Recorded lifecycle

An egg starts as **laid**. The existing domain model then allows:
- Laid → fertilized, with a same-species male sire.
- Laid → infertile, with a recorded reason.
- Fertilized → incubating, with an explicit incubation start and due time.
- Incubating → incubating, when a new viable candling observation is recorded.
- Incubating → hatched, with a persisted same-species hatchling whose known birth hour matches the hatch event.
- Incubating → failed, with a recorded reason; a non-viable candling result retains its exact observation time.

The SQLite store writes the current egg state. Database triggers append a corresponding lifecycle event in the same statement/transaction. Clutch identity, egg identity/laid facts, and lifecycle event history cannot be edited or deleted.

## Integrity rules

- Clutch dam must be a known-age female chicken or domestic duck currently owned by the same farm.
- Egg species, dam, farm, and laying time must match the clutch.
- A fertilization sire must be a male of the same species currently owned by the same farm.
- Incubation requires a positive due interval and an event time matching the incubation start.
- Candling observations must move forward through the incubation window.
- A hatch event must be at or after due time and point to a same-farm hatchling of the same species with known birth time equal to the hatch event.
- Infertile and failed outcomes require an explicit reason.
- Egg and clutch history is retained; state changes append lifecycle events.

## Current limitations

- Per-bird laying schedules and due-attempt catch-up are persisted by migration 0027.
- The Unity prototype exposes mating exposure recording, fertility assessment, incubation start, candling, parent marker-genotype entry, and hatchling registration through the Avian Hatchery Workbench. Hatchling identity, parentage, inherited genotype loci, ownership, and the egg hatch event are committed in one SQLite transaction.
- The persistence layer does not infer embryo viability or guarantee hatch success. Fertility is a seeded simulation assessment using recorded mating exposure plus user-configured sperm-storage window and probability; candling remains a player-entered observation.
- Parent marker genotypes are player-entered, immutable marker pairs. They are inherited by offspring but do not change appearance, production, health, or performance until validated marker-to-trait mappings are added.
- Cross-breed offspring registration is intentionally blocked until the breed registry supports explicit crossbred identities. The current hatch workflow requires both parents to share the same registered breed.
- Hatchling sex remains Unknown; a separate validated sexing observation is required before using the animal in sex-dependent systems.
- Species-specific incubation durations remain owned by the biological profile/service layer, not this schema. The hatchery workbench currently blocks cross-breed hatchling registration until a dedicated crossbreed registry exists. Player-defined genetic marker loci are inherited but do not yet affect visible phenotype or production.

## Verification

The persistence tests cover a complete fertilized → incubating → candled → hatched path, an infertile path, a non-viable embryo failure path, wrong-farm/species/parentage rejection, immutable mating/clutch/egg/event history, farm-wide egg listing, validated domain restoration, atomic hatchling/genotype/egg persistence, and backup/restore.
