# Growth reference coverage — seven playable species

This document records the current evidence-backed growth-reference layer. A reference is a population benchmark, not a promise that every individual animal will follow the curve. Runtime growth still needs to account for individual genetics, sex, nutrition, health, housing, climate, and management.

## Current reference coverage

| Playable species | Reference population / breed | Reported age coverage | Available measurements | Evidence class |
|---|---|---|---|---|
| Cattle | Bali cattle, regional source populations (South Sulawesi, NTT and other supported regions) | Birth, 120 d, 205 d, 365 d, first-calving (~30 mo), adult (~5 y) | Live weight | Peer-reviewed / Indonesian source population |
| Chicken | Ross 308 / Ross 308 FF, as-hatched | Daily, day 0–56 | Live-weight objectives only in the current age-band reference; source also publishes daily/cumulative feed and FCR, which are not yet represented by this reference type | Industry performance objectives |
| Goat | Kacang kids (male/female); Peranakan Etawah females | Birth and ~3-mo weaning; PE age bands 0.5–4 y | Live weight, SD where reported | Peer-reviewed / Indonesian National Standard |
| Sheep | Garut sheep | 6, 9 and 12 mo | Live weight | Peer-reviewed Indonesian population |
| Pig | US commercial-genetics weaned pigs | 6–26 weeks, two-week intervals | Live weight, daily gain, daily feed intake, FCR | University extension reference |
| Domestic duck | Pekin; Cherry Valley and Orvia averaged together | Day 0, 7, 14, 21, 28, 32, 35 and 42 | Four separate seasonal mean live-weight references; seasonal min/max are not stored as a statistical deviation | Industry / extension reference |
| Horse | Thoroughbred colts and fillies from a Brazilian farm population | Birth, 6, 12 and 18 mo | Live weight and withers height, sex-specific mean and SD | Peer-reviewed study |

## Source register and scope notes

### Cattle — Bali cattle
- Source: [Sapi Bali di Daerah Sumber Bibit dan Peluang Pengembangannya](https://repository.pertanian.go.id/server/api/core/bitstreams/2f91dcff-855d-41d0-8b8f-fe8f9c74e15f/content).
- Regional source populations are kept separate. Where a source reports a range, the current curve stores its midpoint and explicitly documents that it is not an individual prediction.

### Chicken — Ross 308
- Source: [Aviagen, Ross 308 / 308 FF Broiler Performance Objectives (2022)](https://appec-h.com/wp-content/uploads/2024/07/RossxRoss308-BroilerPerformanceObjectives2022-EN-1.pdf).
- The as-hatched reference preserves daily values from placement through day 56. The source describes performance objectives under good management and recommended nutrient levels. On-farm body weight includes feed in the intestinal tract; cumulative feed is per living bird; FCR includes placement weight and excludes mortality.
- The source itself warns that climate, feed ingredients, nutrient density and management can reduce achieved performance. It is a target reference, not a guaranteed farm result.

### Goat — Kacang and Peranakan Etawah
- Kacang source: [Kambing Kacang, Salah Satu Sumber Daya Genetik](https://repository.pertanian.go.id/bitstream/handle/123456789/11912/kambing%20Kacang2013.pdf).
- Peranakan Etawah source: [SNI 7352:2008 — Peranakan Etawah Goat Quantitative Characteristics](https://repository.pertanian.go.id/server/api/core/bitstreams/c86b5624-f8e8-4f02-b0fc-0f7c685d0bb7/content).
- Kacang male and female kid weights are separate. PE benchmarks are female age bands; they are not silently applied to males or other goat breeds.

### Sheep — Garut
- Source: [Pertumbuhan Domba Lokal dan Komposit di Indonesia](https://repository.pertanian.go.id/server/api/core/bitstreams/06e9a632-fee6-4dd7-ab7f-b81cf73e1751/content).
- Current points are reported population means at 6, 9 and 12 months. The data are not interpolated into unsupported ages and are not a universal sheep curve.

### Pig — commercial genetics
- Source: [Iowa State University Extension and Outreach, Introduction to Raising Pigs](https://www.porkgateway.iastate.edu/resource/introduction-raising-pigs).
- The table is adapted from Carr (1998) and assumes healthy pigs of commercial genetics in a thermoneutral environment on a balanced diet. Values are converted from pounds to kilograms without changing the reported FCR. This is a commercial population reference, not a Duroc-, Landrace- or Yorkshire-specific claim.

### Domestic duck — Pekin
- Source: [Netzwerk Fokus Tierwohl, Peking Duck Fattening — Weight Development Over the Year](https://www.fokus-tierwohl.de/en/gefluegel/fachinformationen-wassergefluegel/01-pekingentenmast/druckversion).
- The cited table reports seasonal target weights averaged for Cherry Valley and Orvia strains (Duck-Tec Brüterei GmbH data, May 2023). The game stores four separate seasonal curves (spring, summer, autumn and winter) at the eight exact reported ages. Seasonal spread is not mislabeled as a statistical standard deviation; a derived four-season average and range can be added to a future comparison view.

### Horse — Thoroughbred
- Source: [Dias de Castro et al. (2021), Body Development from Birth to 18 Months of Age of Thoroughbred Foals in Brazil](https://doi.org/10.26502/ijpaes.202110).
- The study followed 119 foals (60 colts, 59 fillies) from one farm in São José dos Pinhais, Paraná, Brazil, across five generations from 2008–2012. Sex-specific body-weight and withers-height means and standard deviations are retained at birth, 6, 12 and 18 months. This is a useful Brazilian Thoroughbred reference, not a universal equine growth curve.

## Implementation rules

1. Reference objects retain their source title, URL, publisher, population scope and evidence grade.
2. Exact age points are returned only when the source reports that age. No hidden interpolation or extrapolation is performed by reference lookup.
3. Population means and ranges are never represented as deterministic individual outcomes.
4. Breed- or population-specific data must not be silently reused for another breed or sex.
5. Growth references are inputs to future individual growth simulation. They do not yet constitute a complete, validated seven-species biological runtime.
6. Production targets and FCR must be adjusted by health, climate, ration quality, mortality, housing and management before they drive the farm economy.
