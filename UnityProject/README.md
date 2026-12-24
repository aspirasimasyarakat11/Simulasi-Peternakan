# Livestock Dynasty — Unity 6 prototype

This folder is the first Unity-facing vertical-slice scaffold. It is deliberately a visual/gameplay blockout, not the finished game.

## Open and run

1. Add the UnityProject folder in Unity Hub.
2. Open with Unity 6.0 or a compatible Unity 6 editor.
3. Wait for the local LD.Core, LD.Species and LD.Persistence packages to resolve from the repository src folder.
4. Allow NuGetForUnity to restore `Microsoft.Data.Sqlite` from `Assets/packages.config` (or use NuGet → Restore Packages).
5. Wait for the SQLite database bootstrap to apply the versioned migrations and initialize the local farm.
6. Use the menu item Livestock Dynasty → Create Prototype Scene.
7. Open Assets/Scenes/FarmPrototype.unity and press Play.
8. Use WASD to move and hold the right mouse button to look around.
9. To prepare the cattle art slice, install Blender 5.3 or newer and run `blender --background --python tools/blender/import_cc0_cattle_vertical_slice.py -- --output-root .` from the repository root. The script downloads the pinned CC0 source and exports three FBX LODs. The same build is run by GitHub Actions on main; after a successful main-branch build, the publisher workflow commits the three generated FBX files into this Unity project.
10. After Unity imports the FBX files, run Livestock Dynasty → Build Cattle Vertical Slice Prefab to assemble the skinned LODGroup prefab. For a prefab-only licensed Editor batch-mode run, execute Unity with `-batchmode -quit -projectPath UnityProject -executeMethod LivestockDynasty.UnityPrototype.Editor.CattleVerticalSlicePrefabBuilder.BuildForBatchMode -logFile -`; a successful run emits `LIVESTOCK_DYNASTY_CATTLE_BATCH_VALIDATION:PASS` and exits 0, while failures emit `...:FAIL` and exit 1.
11. For the complete cattle vertical-slice Editor validation, run Unity with `-batchmode -quit -projectPath UnityProject -executeMethod LivestockDynasty.UnityPrototype.Editor.CattleVerticalSliceBatchValidator.BuildAndValidateForBatchMode -logFile -`. This builds the production prefab, creates the URP look-development scene, and validates LOD thresholds, collider coverage, the hero Animator and all four looping activity states, lower-LOD bone rebinding/bind poses, URP materials/textures, camera, lighting and reflection setup. A successful run emits `LIVESTOCK_DYNASTY_CATTLE_VERTICAL_SLICE_VALIDATION:PASS` and exits 0; failures emit `...:FAIL` and exit 1. This is Editor asset validation, not a substitute for visually inspecting the scene in Play Mode or testing a built PC player.
12. Supply the Unity Editor executable path and license activation through your own local/CI environment; do not commit license files or credentials.

## What the prototype demonstrates

- A small 3D farm layout with a barn, paddocks, silo, troughs, trees and a free-fly camera.
- Seven distinct species blockout meshes: cattle, chicken, goat, sheep, pig, duck and horse.
- Click-to-inspect animal interaction with session-only scene IDs plus permanent SQLite AnimalIds, a visible ground selection marker, Escape/empty-ground deselection, and a care-check flag.
- The shared WorldClock domain primitive driving an in-game day/hour HUD.
- A Unity runtime SQLite bootstrap using `Application.persistentDataPath`, 32 checksummed migrations from StreamingAssets, and a named SQLite save-slot manager.
- A persistent player farm record, unknown-evidence prototype breed placeholders, and an opening IDR cash ledger.
- Each of the seven scene animal blockouts is registered with a permanent SQLite `AnimalId`; the ID is also included in the prototype scene snapshot and inspection panel.
- Prototype animals explicitly store `birth_time_known = false` with a zero sentinel. Their age is not inferred from that placeholder; existing animals with verified birth timestamps retain the known flag.
- The Unity world clock restores from SQLite on startup and checkpoints its simulation time, fractional-hour accumulator and speed every 15 real seconds, on manual save, and on application pause.
- Local prototype save/load for animal positions and IDs, care flags, barn placements, cash and simulation time, using a versioned JSON snapshot with atomic file replacement.
- A SQLite-backed feed workbench: source-referenced ingredient analyses, durable stock receipts, individual ration entry, and atomic feed-stock/cash/history settlement.
- An Astra care workbench for the selected registered animal: reloads immutable health observations with original IDs, records new observed signs, accepts explicit operator-entered normalized risk/urgency/confidence signals, validates observation provenance, ranks actions deterministically, and persists queue snapshots in SQLite. It is a decision-support queue, not an automatic diagnosis or treatment system.
- A pinned CC0 dairy-cattle art source, Blender LOD ingestion/export script, and Unity Editor LODGroup prefab builder are included as production tooling. The source is breed-unassigned; the imported FBX files are generated by the verified Blender CI pipeline and are committed to this Unity project after the main-branch build succeeds.
- Persistent demo milk-sale income (classified as other income until production is connected) and prototype barn placement; barn placement and its construction debit commit in one transaction.
- Prototype barn blockouts are stored in a clearly separate table from welfare-certified building blueprints. They are not yet operational livestock housing.

## Explicitly not complete

- Animal meshes are primitive low-poly placeholders, not realistic breed-specific production models or rigged animations.
- Prototype save/load writes a local JSON snapshot under Unity's persistent data path; it is not yet the authoritative SQLite save-slot system.
- Feed stock, ingredient analyses, ration event history and feed-related finance transactions are stored in SQLite, not duplicated into the JSON scene snapshot. Loading the scene reconnects the workbench to those persisted records.
- The milk-sale ledger and prototype barn placement are persistent, but the prototype barn blockouts are not yet linked to the final building blueprint, welfare, capacity or custom-construction systems.
- SQLite is initialized in Unity through the local LD.Persistence package and NuGetForUnity; the actual Unity Editor import/native SQLite loading and PC player runtime still require verification.
- The feed workbench, world clock, permanent animal identity links, milk-sale income and prototype barn placements now use SQLite. Final building functionality and welfare validation remain separate unfinished systems.
- Animal selection is session-only. The old visual care-check flag remains a manual annotation; the Astra care workbench is a separate persisted observation/assessment queue and is not a biological health simulation.
- No final art, audio, pathfinding, worker AI, construction placement validation, full UI, or optimized player build is included yet.

The domain, species and persistence packages are shared from src/LD.Core, src/LD.Species and src/LD.Persistence; do not copy those sources into Assets.
