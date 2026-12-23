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

## What the prototype demonstrates

- A small 3D farm layout with a barn, paddocks, silo, troughs, trees and a free-fly camera.
- Seven distinct species blockout meshes: cattle, chicken, goat, sheep, pig, duck and horse.
- Click-to-inspect animal interaction with session-only scene IDs plus permanent SQLite AnimalIds, a visible ground selection marker, Escape/empty-ground deselection, and a care-check flag.
- The shared WorldClock domain primitive driving an in-game day/hour HUD.
- A Unity runtime SQLite bootstrap using `Application.persistentDataPath`, 18 checksummed migrations from StreamingAssets, and a named SQLite save-slot manager.
- A persistent player farm record, unknown-evidence prototype breed placeholders, and an opening IDR cash ledger.
- Each of the seven scene animal blockouts is registered with a permanent SQLite `AnimalId`; the ID is also included in the prototype scene snapshot and inspection panel.
- Prototype animals explicitly store `birth_time_known = false` with a zero sentinel. Their age is not inferred from that placeholder; existing animals with verified birth timestamps retain the known flag.
- The Unity world clock restores from SQLite on startup and checkpoints its simulation time, fractional-hour accumulator and speed every 15 real seconds, on manual save, and on application pause.
- Local prototype save/load for animal positions and IDs, care flags, barn placements, cash and simulation time, using a versioned JSON snapshot with atomic file replacement.
- A SQLite-backed feed workbench: source-referenced ingredient analyses, durable stock receipts, individual ration entry, and atomic feed-stock/cash/history settlement.

## Explicitly not complete

- Animal meshes are primitive low-poly placeholders, not realistic breed-specific production models or rigged animations.
- Prototype save/load writes a local JSON snapshot under Unity's persistent data path; it is not yet the authoritative SQLite save-slot system.
- Feed stock, ingredient analyses, ration event history and feed-related finance transactions are stored in SQLite, not duplicated into the JSON scene snapshot. Loading the scene reconnects the workbench to those persisted records.
- Milk-sale and barn-construction buttons still use temporary in-memory cash and scene state; they are not yet connected to the SQLite ledger/building stores.
- SQLite is initialized in Unity through the local LD.Persistence package and NuGetForUnity; the actual Unity Editor import/native SQLite loading and PC player runtime still require verification.
- The feed workbench, world clock and permanent animal identity links now use SQLite. Milk sales and barn construction are the remaining major prototype money/scene actions that still need persistence integration.
- Animal selection is session-only; the care-check flag is included in the local prototype snapshot but is still only a manual annotation, not a persisted health assessment or biological health simulation.
- No final art, audio, pathfinding, worker AI, construction placement validation, full UI, or optimized player build is included yet.

The domain, species and persistence packages are shared from src/LD.Core, src/LD.Species and src/LD.Persistence; do not copy those sources into Assets.
