# Growth reference coverage — seven playable species

This document records the current evidence-backed growth-reference layer. A reference is a population benchmark, not a promise that every individual animal will follow the curve. Runtime growth still needs to account for individual genetics, sex, nutrition, health, housing, climate, and management.

## Current reference coverage

| Playable species | Reference population / breed | Reported age coverage | Available measurements | Evidence class |
|---|---|---|---|---|
| Cattle | Bali cattle, regional source populations (South Sulawesi, NTT and other supported regions) | Birth, 120 d, 205 d, 365 d, first-calving (~30 mo), adult (~5 y) | Live weight | Peer-reviewed / Indonesian source population |
| Chicken | Ross 308 / Ross 308 FF, as-hatched; KUB male and female (Teluk Cati population) | Daily, day 0–56 (Ross); exact age points day 1 and months 1–6 (KUB) | Live weight, daily feed intake, cumulative feed intake, FCR (Ross); sex-specific live-weight means (KUB) | Industry performance objectives; peer-reviewed regional population table |
| Goat | Kacang kids (male/female); Peranakan Etawah females | Birth and ~3-mo weaning; PE age bands 0.5–4 y | Live weight, SD where reported | Peer-reviewed / Indonesian National Standard |
| Sheep | Garut sheep | 6, 9 and 12 mo | Live weight | Peer-reviewed Indonesian population |
| Pig | US commercial-genetics weaned pigs; North Insana local pigs (mixed sex) | 6–26 weeks, two-week intervals (commercial); 1–4 months, 5–12 months, >12 months (North Insana) | Live weight, daily gain, daily feed intake, FCR (commercial); age-band mean weight and SD (North Insana) | University extension; peer-reviewed regional population study |
| Domestic duck | Pekin; Cherry Valley and Orvia averaged together; local white Muscovy (unsexed) | Day 0, 7, 14, 21, 28, 32, 35 and 42 (Pekin); Gompertz model bounded to day 0–112 (Muscovy) | Mean live weight plus seasonal min/max (Pekin); sourced Gompertz model parameters and inflection point (Muscovy) | Industry / extension; peer-reviewed Indonesian population study |
| Horse | Thoroughbred colts and fillies from a Brazilian farm population | Birth, 6, 12 and 18 mo | Live weight and withers height, sex-specific mean and SD | Peer-reviewed study |

## Source register and scope notes

### Cattle — Bali cattle
- Source: [Sapi Bali di Daerah Sumber Bibit dan Peluang Pengembangannya](https://repository.pertanian.go.id/server/api/core/bitstreams/2f91dcff-855d-41d0-8b8f-fe8f9c74e15f/content).
- Regional source populations are kept separate. Where a source reports a range, the current curve stores its midpoint and explicitly documents that it is not an individual prediction.

### Chicken — Ross 308
- Source: [Aviagen, Ross 308 / 308 FF Broiler Performance Objectives (2022)](https://en.aviagen.com/assets/Tech_Center/Ross_Broiler/RossxRoss308-BroilerPerformanceObjectives2022-EN.pdf).
- The as-hatched reference preserves daily values from placement through day 56. The source describes performance objectives under good management and recommended nutrient levels. On-farm body weight includes feed in the intestinal tract; cumulative feed is per living bird; FCR includes placement weight and excludes mortality.
- The source itself warns that climate, feed ingredients, nutrient density and management can reduce achieved performance. It is a target reference, not a guaranteed farm result.

### Chicken — KUB
- Source: [Development of KUB Chicken in South Kalimantan](https://doi.org/10.14334/wartazoa.v27i1.1303).
- The article reports sex-specific means for a KUB population in Teluk Cati, Hulu Sungai Utara, South Kalimantan, at day 1 and 1–6 months, reproducing data attributed to Suryana et al. (2014). The cited table does not report standard deviations. These exact-age points are not interpolated and are not a universal KUB target.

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

### Domestic duck — local white Muscovy
- Source: [Susanti & Purba (2017), The growth of local white muscovy during starter and grower periods](https://doi.org/10.14334/jitv.v22i2.1615).
- The Gompertz model is based on 168 unsexed local white Muscovy ducks observed from day-old duck through 112 days. The equation parameters and reported inflection point are retained. The model is bounded to the observed study window and is not applied to common domestic ducks or other Muscovy lines. The asymptote parameter is not treated as observed weight at day 112.

### Domestic duck — Pekin
- Source: [Netzwerk Fokus Tierwohl, Peking Duck Fattening — Weight Development Over the Year](https://www.fokus-tierwohl.de/en/gefluegel/fachinformationen-wassergefluegel/01-pekingentenmast/druckversion).
- The cited table reports seasonal target weights averaged for Cherry Valley and Orvia strains (Duck-Tec Brüterei GmbH data, May 2023). `PekinDuckGrowthReferenceFactory` stores the mean of the four seasonal curves and preserves the published seasonal minimum and maximum at the eight exact reported ages. The seasonal spread is not mislabeled as a statistical standard deviation.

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
