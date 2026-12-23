# Poultry performance workbench

## Player workflow

1. Select a registered chicken or domestic duck in the 3D farm.
2. Open **Poultry growth workbench** from the prototype farm panel.
3. Enter measured live weight, body-condition score, observed health, hydration and stress scores.
4. Save the condition snapshot. The record is immutable and stored in SQLite with the farm, animal ID and simulation hour.
5. When the animal has a known birth time and its registered species/breed matches a sourced performance reference at the exact age, the workbench shows the population benchmark comparison.

## Comparison rules

- Species and registered breed/line must match exactly (case-insensitive).
- Birth time must be known. The workbench never estimates age from scene placement or appearance.
- The reference must contain the exact age in whole days. Missing ages are not interpolated or extrapolated.
- Mixed-sex/as-hatched references accept unknown sex. A sex-scoped reference requires a matching recorded sex.
- The displayed deviation is measured weight minus the reference mean.
- Pekin duck comparison preserves the published seasonal minimum and maximum. Being inside that range is descriptive, not a health certification.
- Ross daily feed intake, cumulative feed and FCR are shown only as source reference objectives. The workbench does not infer the individual bird's feed intake or FCR from weight.

## Reference coverage

- Ross 308 / 308 FF: as-hatched day 0–56 daily performance objectives from Aviagen (2022), including weight, daily feed intake, cumulative feed and FCR.
- Pekin: Cherry Valley and Orvia seasonal mean-weight targets with the observed seasonal minimum and maximum at days 0, 7, 14, 21, 28, 32, 35 and 42 (Duck-Tec Brüterei GmbH data, May 2023).

These commercial references are not universal poultry targets. They must not be silently applied to KUB, Alabio, Mojosari, Muscovy, or unassigned prototype animals. If the registered breed/line has no matching reference, the workbench records measured condition but deliberately shows no benchmark comparison.

## Explicit limitations

This is a measured-condition recorder and population-reference comparison, not a complete growth simulation. It does not automatically change animal weight, predict future growth, recommend rations, diagnose disease, or approve husbandry. Actual growth still depends on genetics, sex, diet, health, housing, climate and management. Unity Editor compilation, scene playtesting and visual QA remain required.
