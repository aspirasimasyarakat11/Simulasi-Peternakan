# Horse Training and Recovery Observations

Last reviewed: 2026-12-23

## Purpose

This subsystem records measured post-session recovery observations for an individual horse. It is an evidence-backed data-capture feature, not a diagnostic engine and not an automatic training prescription.

Each observation is attached to one completed horse-training session and stores:
- Minutes after the session ended.
- Measured heart rate (bpm), respiratory rate (breaths/min), or both.
- A player-defined protocol code.
- Environment and observation notes.
- The timestamp when the record was entered.

The protocol code and minute mark allow the player to compare observations made at the same checkpoints. The player should keep the exercise workload, measurement method, footing, environment, and recovery procedure as consistent as practical. The game only displays measured changes; it does not label a horse fit/unfit, fatigued, injured, or medically abnormal.

## Evidence and implementation boundaries

### Standardization and individual response

Oklahoma State University Extension describes recovery heart rate as a useful indicator of recovery and emphasizes comparing it at the same time points and under similar environmental conditions. Its conditioning guidance also discusses walking/trotting cool-down as a way to support lactate clearance and recovery.

Implementation: observations store an exact minutes-after-end value and a protocol code. The current UI comparison groups only the same protocol code and minute mark. It does not infer that a lower value proves improved fitness, because workload, excitement, weather, hydration, measurement quality, and other factors can differ.

### Individualized progression and recovery

The 2026 review in *Equine Veterinary Education* identifies overload, recovery, progression, individuality, periodisation, reversibility, and specificity as fundamental training principles. It also describes standardized exercise tests as tools for evaluating an individual horse's physiological response to controlled workloads.

Implementation: no universal weekly increase, recovery threshold, or training prescription is hard-coded. The records are intended to support later, discipline-specific assessment after enough comparable observations and validated parameters exist.

### Pre-ride checks and recovery examples

UConn Extension's June 2025 fact sheet discusses pre-ride visual checks and measured resting heart/respiratory rates. It gives example recovery observations after aerobic-threshold work, including reference checkpoints at two and ten minutes. These are educational examples tied to a described workload, not universal cut-offs for every horse, breed, discipline, environment, or measurement protocol.

Implementation: the UI lets the player choose the minute mark and protocol tag rather than enforcing those example values. The application does not diagnose pain, illness, dehydration, overtraining, or injury from these observations.

### Progressive fitness programmes

The British Horse Society recommends tailoring exercise to the horse's activity and current capability, progressing gradually, changing one training variable at a time, and allowing rest and recovery. It also notes that an injured horse's programme should be discussed with a veterinarian.

Implementation: these principles are recorded as design constraints for future adaptive training. The current release stores sessions and observations only; it does not automatically alter fitness, fatigue, injury state, or training load.

The Unity workbench also reports descriptive training volume over the current and immediately preceding 168-hour simulation windows (seven in-game days). It shows recorded session count, minutes by intensity, distance coverage, and duration-weighted measured heart rate. A comparison is shown only when a full previous window exists; percentage change is omitted when the previous window has no recorded minutes. Only sessions fully contained in each reporting window are counted, so a session crossing a window boundary is not prorated. This 168-hour window is a user-interface reporting choice, not a validated equine training-load threshold.

## Sources

1. Oklahoma State University Extension, Kris Hiney, *Physical Conditioning of Horses*, AFS-3983 (published February 2017): https://extension.okstate.edu/fact-sheets/physical-conditioning-of-horses
2. Eggenval et al. review, *The Use of Exercise Testing to Assess Training Efficacy in Sport Horses*, *Equine Veterinary Education* (first published 15 February 2026): https://doi.org/10.1111/eve.70057
3. University of Connecticut Extension, Jenifer Nadeau, *Conditioning to Prevent Fatigue, Injury and/or Lameness in the Horse: Second of A Two Part Series on Conditioning*, EXT122 (June 2025): https://doi.org/10.61899/ucext.v2.122.2025
4. British Horse Society, *Developing a Fitness Programme*: https://www.bhs.org.uk/horse-care-and-welfare/health-care-management/horse-health/horse-fitness/developing-a-fitness-programme/

## Review status

- Measurement schema and append-only persistence: implemented and tested.
- Same-protocol / same-minute descriptive comparison: implemented in the Unity prototype workbench.
- Automatic diagnosis, injury risk scoring, fitness progression, and discipline-specific prescriptions: not implemented; blocked pending suitable individual-level evidence and validation.
