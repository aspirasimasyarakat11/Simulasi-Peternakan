# Reproductive Reference Data — Starter Set

Status: **reference-seeded; not yet approved as final gameplay balance data**.

These values are approximate reference averages intended to initialize research profiles. They must not be treated as universal breed constants. Breed, line, parity, environment, nutrition, management, and measurement conventions can change actual duration. Species modules must support profile overrides and uncertainty ranges before gameplay integration.

## Starter reference values

| Playable species | Parameter | Reference value | Scope / caveat |
|---|---|---:|---|
| Cattle | Gestation average | 283 days | Beef cattle reference average from NMSU Extension |
| Goat | Gestation average | 150 days | General goat reference average |
| Sheep | Gestation average | 150 days | General sheep reference average |
| Pig | Gestation average | 114 days | Swine reference average |
| Horse | Gestation average | 340 days | Horse reference average |
| Chicken | Egg incubation | 21 days | Domestic chicken |
| Domestic duck | Egg incubation | 28 days | General domestic duck reference |
| Muscovy duck | Egg incubation | 35 days | Separate duck variant; do not apply to all ducks |

## Sources

1. New Mexico State University Cooperative Extension, *The Julian Date Calendar: A Helpful Tool for Livestock Management Decisions*, Guide B-130. The table gives beef cow 283 days, sheep 150, goat 150, swine 114, and horse 340 as average gestation durations. [Source](https://pubs.nmsu.edu/_b/B130/)
2. MSD Veterinary Manual, Harry W. Momont, DVM, PhD; reviewed by Joyce Carnevale, DVM, DABVP, *The Reproductive System in Animals*, revised February 2025. The approximate incubation table lists chicken 21 days, domestic duck 28 days, and Muscovy duck 35 days. [Source](https://www.msdvetmanual.com/reproductive-system/reproductive-system-introduction/the-reproductive-system-in-animals)

## Implementation rules

- The values are stored as sourced profile parameters, not embedded as hard-coded constants in generic reproduction logic.
- Every parameter retains source title, source URI, publisher, evidence grade, population/breed scope, and notes.
- Muscovy incubation is represented separately from the general duck incubation value.
- Do not infer exact cattle days from the MSD Manual's rounded “9 months”; the 283-day starter average comes from the NMSU Extension table.
- These values do not yet activate a species reproduction module or guarantee a specific due date. A production-ready system must add breed/line ranges, stochastic variation, calendar conversion, and veterinary review.
- Chicken and duck incubation must eventually model individual eggs, fertility, clutch management, embryo development, temperature/humidity, candling, and hatch outcomes rather than treating the clutch as a mammalian gestation.
