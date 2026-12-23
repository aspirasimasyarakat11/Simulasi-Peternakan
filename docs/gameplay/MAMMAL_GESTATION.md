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

The persistence/domain layer and a Unity mammalian breeding workbench are implemented. The workbench requires measured condition records for both parents and explicit farm policy inputs for breeding ages, health threshold, kinship limit, recovery and expected offspring range; it then checks eligibility and persists a gestation. These policy values are not silently defaulted or saved as universal species constants. Each new gestation now stores an immutable snapshot of minimum/maximum female and male ages, minimum health score and maximum pedigree relationship coefficient. Older cycles migrated from before this feature are explicitly marked `legacy_unrecorded`; their missing thresholds are not reconstructed or guessed. Policy presets are not yet saved for reuse across cycles. The atomic mammalian birth store and Unity delivery workbench are now available. The animal genetics workbench records user-provided allele pairs for inheritance; these entries are explicitly unverified and do not create trait effects. The delivery UI requires a due cycle, both persisted parent genotype records, an explicit registered offspring breed/line, observed litter/foal count and observed sex for every offspring. It uses deterministic Mendelian sampling and commits all offspring identities, parentage, genotype loci, ownership and cycle completion together. Scene blockouts are spawned after the database transaction; if scene spawning fails, the persisted birth remains valid and needs a scene refresh. Avian reproduction must continue using the separate individual-egg lifecycle.


## Player delivery workflow

1. Record genotype entries for the dam and sire using the Animal Genetics workbench. These records are unverified user inputs and are used for inheritance only.
2. Wait until the gestation due hour.
3. Open Mammalian Birth Delivery and select the due cycle.
4. Choose a registered offspring breed/line, select the observed litter/foal count, and record the observed sex of each offspring.
5. Deliver. The database transaction creates each offspring with a permanent ID, dam/sire parentage, known birth hour, farm ownership and inherited genotype, then completes the gestation and sets the postpartum next-eligible hour.

The prototype requires sex to be observed and selected; it does not silently assign an unknown sex. Delivery is blocked if either parent lacks a persisted genotype record.