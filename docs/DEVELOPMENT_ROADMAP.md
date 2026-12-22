# Livestock Dynasty — Development Roadmap

This roadmap tracks implementation, not design approval. A feature is complete only when source, automated tests, and integration evidence exist.

## Milestone 0 — Repository and domain foundation
- [x] Repository baseline and project scope
- [x] Core identity, simulation time, lifecycle, event envelope
- [x] Species module contract and seven-species allowlist
- [x] .NET Standard 2.1 domain project structure
- [x] .NET 8 automated test project and GitHub Actions workflow added
- [x] World clock snapshot and persistence contract
- [x] Event journal sequencing coordinator
- [ ] CI workflow green and code review complete
- [ ] Persistent SQLite adapter and migrations exercised

## Milestone 1 — Genetic identity and breeding
- [ ] Species-specific chromosome / locus definitions
- [ ] Genotype, phenotype, and condition represented separately
- [ ] Inheritance engine with deterministic seeded randomness
- [ ] Pedigree graph, inbreeding coefficient, relationship checks
- [ ] Breeding eligibility, conception, gestation, birth, and offspring records
- [ ] Genetic test observations that reveal but never mutate genotype

## Milestone 2 — Seven biological simulation modules
- [ ] Cattle
- [ ] Chicken
- [ ] Goat
- [ ] Sheep
- [ ] Pig
- [ ] Duck
- [ ] Horse
- [ ] Nutrition, welfare, disease, growth, reproduction, and production validation per species

## Milestone 3 — Farm operations and economy
- [ ] Feed formulation, inventory, and ration planning
- [ ] Housing, welfare, capacity, sanitation, and environmental simulation
- [ ] Production, processing, storage, contracts, and market pricing
- [ ] Staff, research, machinery, maintenance, logistics, and operating costs
- [ ] Money sinks and scalable late-game progression

## Milestone 4 — Construction and world systems
- [ ] Ready-made building templates
- [ ] Template customization with complexity/material/labor cost
- [ ] Freeform construction with safety, capacity, and species compliance
- [ ] Terrain, utilities, roads, storage, and facility connectivity

## Milestone 5 — Horses and competition
- [ ] Breed-aware horse specialization and registries
- [ ] Flat racing, sprint, endurance, harness, and performance/show tracks
- [ ] Training, fatigue, injury, recovery, rider, equipment, and event rules

## Milestone 6 — Game client and production content
- [ ] Unity 6 LTS client and URP project
- [ ] Realistic seven-species models, breed morphs, rigs, animation, and materials
- [ ] Farm UI, animal inspection, pedigree, production, and market interfaces
- [ ] Save/load, performance profiling, accessibility, and packaging

## Completion standard
No milestone is called finished solely because its design document exists. Each must have implemented source, tests where applicable, and documented limitations. Unity playability and production-ready 3D assets require separate verified builds and content reviews.
