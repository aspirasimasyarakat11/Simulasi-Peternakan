# Mammalian gestation persistence

## Scope

This subsystem records gestation cycles for cattle, goats, sheep, pigs and horses. Chickens and domestic ducks remain on individual egg, mating and incubation records; the mammalian cycle store rejects avian species.

## Evidence-seeded duration adapters

| Species / production scope | Reference duration | Source handling |
|---|---:|---|
| Beef cattle | 283 days | Sourced beef-cattle gestation average |
| Goat | 150 days | Midpoint of the cited 148–152 day range |
| Meat sheep | 145.5 days | Midpoint of the sourced 144–147 day range |
| Wool sheep | 149.5 days | Midpoint of the sourced 148–151 day range |
| Pig | 114 days | Sourced swine gestation average |
| Horse | 340 days | General equine reference average |

These durations are reference adapters, not guarantees for each breed or individual. Minimum breeding ages, postpartum recovery duration and expected offspring counts remain explicit configuration inputs; they are not silently invented by the factory.

## Persistence and validation

- A cycle stores farm, dam, sire, species, start/due simulation hour, expected offspring range, configured recovery hours, status and outcome.
- Both parents must be currently owned by the recording farm, alive, the same species, recorded female/male respectively, and have verified birth times.
- Only one active gestation may exist per dam.
- A cycle can complete only at or after its due hour, and the actual offspring count must be inside the configured expected range.
- Completing a cycle records the next eligible hour as completion hour plus the configured recovery period.
- An aborted cycle records its reason and end hour but does not create a postpartum recovery window.
- Identity/schedule fields are immutable. Terminal outcomes cannot be edited or deleted.
- All transitions are transactional and use a status guard to prevent double completion or double abort.

## Explicit limitations

The persistence and domain layer is implemented; a player-facing mammalian breeding workbench and Unity scene flow are still open. Completing a gestation cycle does not automatically invent offspring identities, sex, genotype or birth time. Offspring registration and parentage linkage must be explicit. Avian reproduction must continue using the separate individual-egg lifecycle.
