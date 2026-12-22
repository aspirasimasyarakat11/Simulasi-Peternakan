# Avian Incubation Reference Data

Status: initial evidence-backed operating profiles for general chicken and common domestic duck eggs. These are simulation configuration references, not guarantees of hatch success or universal breed-specific prescriptions.

## General chicken — forced-air incubator

- Incubation duration: 21 days.
- Setting temperature: 99.5–100.5°F (approximately 37.5–38.1°C) in Texas A&M AgriLife guidance; the current code seed uses a conservative 37.5–37.8°C configured envelope pending a breed/line-specific review.
- Relative humidity: 55–60% in Texas A&M AgriLife guidance.
- Turning: record at least 3–5 turns per 24 hours; automatic systems may turn hourly.
- Stop turning and enter lockdown: day 18.
- Hatch phase humidity in the source guidance: 65–70% RH.

Source: Texas A&M AgriLife Extension, *Tips for a Successful Hatch*, https://poultry.tamu.edu/wp-content/uploads/sites/14/2023/07/EPS-003-Tips-for-a-Successful-Hatch.pdf

## Common domestic duck — Cornell Duck Research Laboratory

- Incubation duration: about 28 days for common ducks such as Pekin.
- Setter temperature: 37.5°C.
- Setter relative humidity: 55%.
- Turning: minimum 4 times per day; automatic systems commonly turn hourly.
- Transfer to hatcher / stop turning: day 25.
- Hatcher humidity: source says to open vents fully near hatch and remove ducklings once 90–95% are dry; exact RH setpoint is not supplied on this page and must not be invented in the species profile.
- Egg weight loss and air-cell development can be tracked as additional hatchery indicators; Cornell cites about 14% weight loss by day 25 for common duck eggs.

Source: Cornell University College of Veterinary Medicine, Duck Research Laboratory, *Hatching Duck Eggs*, https://www.vet.cornell.edu/animal-health-diagnostic-center/programs/duck-research-laboratory/hatching-duck-eggs

## Important implementation limits

1. Relative humidity (%) and wet-bulb temperature are different measurements. Mississippi State Extension's table reports humidity as wet-bulb temperature, so those figures are not copied into RH fields.
2. Chicken and duck profiles are separate. Duck values are not inherited from chicken defaults.
3. Muscovy duck requires a separate profile. Published incubation duration is approximately 35–37 days; detailed stage settings will be added only after a reviewed source profile is established.
4. Current engine assesses a reading against configured ranges. It does not yet calculate embryo survival probability, heat exposure dose, egg weight loss, hatchability, or chick quality.
5. The first chicken lockdown RH range is seeded from Texas A&M's 65–70% RH advice. Duck lockdown RH remains provisional and should be treated as research-pending rather than validated; the current constructor seed is a software placeholder, not a final duck biological recommendation.
6. Hatchling creation, inherited genotype, pedigree linking, and individual chick/duckling lifecycle are separate upcoming implementation steps.
