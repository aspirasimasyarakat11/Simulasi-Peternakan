# Avian Egg and Clutch Persistence

Last reviewed: 2026-12-23

## Scope

Migration 0026 persists individual chicken and domestic-duck eggs, their clutch grouping, current lifecycle state, and immutable lifecycle events. It is a persistence layer for the existing domain lifecycle; it does not calculate laying frequency, fertility probability, incubation duration, or hatch probability.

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

- Laying schedules and due-attempt catch-up are not yet persisted.
- The Unity prototype does not yet expose an avian egg/clutch workbench.
- The persistence layer does not infer fertility, embryo viability, or hatch outcomes. Those are explicit player/system observations supplied to the domain lifecycle.
- Species-specific incubation durations remain owned by the biological profile/service layer, not this schema.

## Verification

The persistence tests cover a complete fertilized → incubating → candled → hatched path, an infertile path, a non-viable embryo failure path, wrong-farm/species/parentage rejection, immutable clutch/egg/event history, and backup/restore.
