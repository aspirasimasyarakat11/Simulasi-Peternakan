# Astra Architecture — Livestock Dynasty

Status: architecture baseline; first deterministic care-priority primitive implemented, integration in progress
Last reviewed: 2026-12-23

## Purpose

Astra is the game's own simulation intelligence and orchestration layer. It is not a synonym for a hosted language model and must not depend on an online LLM for core gameplay. The simulation remains playable offline and produces deterministic, testable outcomes.

## Non-negotiable system boundaries

1. **Simulation Core owns truth.** Time, animal identity, genetics, inheritance, reproduction, growth, welfare, production, inventory, finance, construction validation, and persistence are deterministic domain rules.
2. **Astra reasons over validated state.** Astra may plan, prioritize, explain, schedule, and recommend actions. It may not invent biological outcomes, bypass domain validation, mutate immutable history, or directly write arbitrary database records.
3. **Unity owns presentation and interaction.** Unity 6 LTS + URP renders the world, handles input, animation, audio, camera, and presentation. It calls application/domain services; it does not become the source of biological truth.
4. **LLMs are optional adapters.** A hosted or local language model may improve natural-language assistance, planning explanations, and NPC dialogue. The game must retain deterministic fallback behavior when no model or network is available.
5. **Evidence travels with parameters.** Biological numeric values require source, population/breed scope, evidence grade, review status, and uncertainty. Unreviewed research data cannot silently become gameplay defaults.

## Logical architecture

```text
Unity Client
  ├─ World / Camera / Input / UI / Audio
  ├─ Animal Presentation (mesh, rig, animation, materials)
  └─ Application Commands and Queries
          │
          ▼
Astra Orchestrator
  ├─ Animal Intelligence
  ├─ Farm Operations Intelligence
  ├─ Breeding Intelligence
  ├─ Economic Intelligence
  ├─ World / NPC Intelligence
  └─ Player-facing Astra Assistant
          │ validated commands / read models
          ▼
Deterministic Simulation Core
  ├─ Species Biology and Evidence Registry
  ├─ Genetics / Pedigree / Reproduction
  ├─ Welfare / Health / Growth / Production
  ├─ Feed / Housing / Staff / Equipment
  ├─ Economy / Market / Construction
  └─ Event Journal / Save Slots / Persistence
```

## Astra module contracts

- **Animal Intelligence:** consumes needs, condition, environment, life stage, and species profile; proposes husbandry priorities. Any state change must be submitted as a validated domain command.
- **Farm Intelligence:** schedules staff, feed, cleaning, handling, maintenance, and logistics against skill, shift, capacity, stock, and facility constraints.
- **Breeding Intelligence:** ranks eligible mating candidates using recorded genotype, pedigree, phenotype observations, and explicit selection objectives. It cannot claim a genotype-to-trait effect without validated marker evidence.
- **Economic Intelligence:** forecasts cash flow and compares options from observed prices, explicit cost inputs, and uncertainty. It must not fabricate live market quotes.
- **World Intelligence:** coordinates weather, calendar, visitors, NPC schedules, and events while keeping random seeds and event inputs reproducible where deterministic replay is required.
- **Astra Assistant:** translates player intent into explainable plans and validated commands; asks for confirmation only for irreversible, high-impact, paid external, or direction-changing actions.

## Command safety and determinism

- All mutations pass through application services and domain validation.
- Commands carry farm ID, simulation timestamp, actor/source, and idempotency key where appropriate.
- Simulation randomness uses explicit seeds and recorded inputs.
- Event history is append-only where the domain requires auditability.
- Save/load must restore the same authoritative state and simulation clock.
- AI-generated text is never accepted as a biological parameter or a persisted fact without validation and provenance.
- Recommendations expose assumptions, evidence quality, and uncertainty.

## Implemented runtime foundation

- `LD.Core/AstraCarePriorityEngine` is the first executable Astra orchestration primitive. It ranks proposed animal-care actions using validated normalized inputs in a deterministic order: welfare risk, time urgency, evidence confidence, then stable species/animal/action keys.
- Each candidate requires a permanent animal ID and a source-assessment reference. Invalid, non-finite, out-of-range, null, and duplicate animal/action inputs are rejected.
- The engine does not diagnose, prescribe treatment, create biological thresholds, or mutate persistence. It only orders candidate actions supplied by validated domain assessments.
- Automated coverage exercises precedence, stable tie-breaking, provenance, input validation, duplicate rejection, and empty queues. The PR workflow passed build, Unity-compatible persistence build, tests, SQLite schema validation, and Unity scaffold validation.
- Remaining integration work: connect domain/species assessments to care candidates, persist explainable decision traces where appropriate, and expose the queue in the Unity client.

## Runtime modes

- **Offline:** deterministic rules, local planners, authored dialogue, and saved world state.
- **Connected:** optional LLM adapter for richer dialogue and planning explanations; core rules remain local.
- **Degraded:** timeouts or model failures fall back to deterministic planners without blocking gameplay.

## Initial implementation order

1. Define command/query boundaries and stable DTOs.
2. Implement deterministic animal needs/decision evaluation per species profile.
3. Add farm task planning and constraint-aware scheduling.
4. Add explainable recommendation records and replayable decision traces.
5. Add optional LLM adapter only after offline behavior and safety boundaries are tested.

## Visual production contract

The visual pipeline is independent of biological authority. Each animal asset is keyed by species, breed/line when supported, sex, life stage, and evidence-backed phenotype descriptors. Missing phenotype evidence uses neutral fallback presentation rather than invented breed traits.

Quality bar:
- anatomically credible proportions and silhouette, not primitive ellipsoids as final assets;
- physically based materials with species-appropriate roughness, color variation, and surface response;
- clean topology and deformation-friendly edge flow around joints, muzzle, shoulders, hips, and legs;
- rig controls for locomotion, head/neck, tail, ears, jaw, and species-specific appendages;
- animation clips for idle, locomotion, eating/drinking, turning, and species-specific behavior;
- LODs, texture budgets, and GPU/CPU profiling for the PC target;
- visual validation in the actual Unity scene under daylight, overcast, and indoor lighting.

A generated or placeholder mesh is a blockout until topology, rigging, materials, animation, and in-engine presentation pass review.
