# Animal condition and poultry performance workbench

## Player workflow

1. Select any registered animal in the 3D farm.
2. Open **Animal condition workbench** from the prototype farm panel.
3. Enter measured live weight, a normalized condition score (0–5), observed health, hydration and stress scores. The normalized condition score is not a species-specific veterinary BCS scale.
4. Save the condition snapshot. The record is immutable and stored in SQLite with the farm, animal ID and simulation hour.
5. For any species, the workbench saves measured condition history. Only chickens and domestic ducks can currently receive a sourced performance comparison, and only when known age and registered species/breed match an exact reference age.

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

This is a measured-condition recorder for all seven species and a population-reference comparison for selected commercial poultry lines, not a complete growth simulation. It does not automatically change animal weight, predict future growth, recommend rations, diagnose disease, or approve husbandry. Actual growth still depends on genetics, sex, diet, health, housing, climate and management. Unity Editor compilation, scene playtesting and visual QA remain required.


## Mammalian breeding use

The same condition recorder supplies the measured health score required by the mammalian breeding workbench. A breeding pair must have recent farm-owned condition records before the configured health threshold can be assessed. The condition score is normalized and should not be treated as a universal species-specific body-condition scoring system.
