# Animal registration workbench

## Player workflow

1. Open **Animal registration** from the Unity farm HUD.
2. Select one of the seven playable species.
3. Select a sourced breed or line from the filtered catalogue.
4. Record sex as female, male or unknown.
5. If birth time is known, enter the animal's age in whole days at the current simulation time. Otherwise leave birth time unknown.
6. Register the animal. The system writes the immutable identity and farm ownership to SQLite, creates a scene blockout with the permanent ID, and selects the new animal for inspection.

## Data integrity

- Breed IDs are persisted against the matching species and are seeded from the curated catalogue before scene animals are registered.
- Breed catalogue inclusion records an identity/line and production-purpose context; it does not imply complete genetic parameters, growth curves, health thresholds or guaranteed performance.
- Birth time is player-supplied. If unknown, the database stores the unknown-time sentinel and age-dependent systems must withhold calculations.
- The entered age cannot exceed the current simulation age. Birth hour is derived only from the player's age entry and the current world clock.
- A newly registered animal receives a permanent animal ID and an ownership record in one repository transaction.
- The scene model remains a temporary species blockout. Breed-specific 3D appearance is not yet implemented.

## Prototype limitations

The workbench creates a new animal; it does not silently reclassify existing animals whose breed is marked as prototype-unassigned. Existing breed assignment requires a separate audited identity-correction workflow. Parentage, genotype and breeding readiness are not invented during registration; they are handled by their dedicated workflows.
