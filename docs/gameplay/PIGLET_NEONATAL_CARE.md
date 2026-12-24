# Piglet neonatal care observations

## Scope

Piglet neonatal care records are append-only observations linked to an individually identified piglet and its farm. They can capture measured birth weight, observed vigor, first-colostrum time, measured colostrum volume and Brix, the current nursing sow (including cross-fostering), survival observation, and operator notes.

Genetic parentage remains on the piglet's permanent animal identity. Changing the nursing sow never changes the genetic dam or sire. Each event is a snapshot; append a new event when care status or nursing arrangement changes.

## Evidence and safety boundaries

- Measurements and status codes are player-entered observations, not diagnoses.
- The system does not infer survival probability, passive transfer, treatment, growth effects, or a universal colostrum target.
- Missing observations remain missing; no values are generated.
- A deceased observation requires a reason; an alive/unknown observation cannot carry a mortality reason.
- A nursing sow must be a female pig currently owned by the same farm.
- Events are immutable and cannot be deleted; corrections are appended as new observations.

## Integration status

Migration 0033 and the SQLite store provide persistence and validation. Unity Editor/Play Mode UI integration remains a separate pending gate.
