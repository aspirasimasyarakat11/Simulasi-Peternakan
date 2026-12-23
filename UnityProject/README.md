# Livestock Dynasty — Unity 6 prototype

This folder is the first Unity-facing vertical-slice scaffold. It is deliberately a visual/gameplay blockout, not the finished game.

## Open and run

1. Add the UnityProject folder in Unity Hub.
2. Open with Unity 6.0 or a compatible Unity 6 editor.
3. Wait for the local LD.Core and LD.Species packages to resolve from the repository src folder.
4. Use the menu item Livestock Dynasty → Create Prototype Scene.
5. Open Assets/Scenes/FarmPrototype.unity and press Play.
6. Use WASD to move and hold the right mouse button to look around.

## What the prototype demonstrates

- A small 3D farm layout with a barn, paddocks, silo, troughs, trees and a free-fly camera.
- Seven distinct species blockout meshes: cattle, chicken, goat, sheep, pig, duck and horse.
- Click-to-inspect animal interaction with unique session-only prototype IDs, a visible ground selection marker, Escape/empty-ground deselection, and a care-check flag.
- The shared WorldClock domain primitive driving an in-game day/hour HUD.
- Local prototype save/load for animal positions and IDs, care flags, barn placements, cash and simulation time, using a versioned JSON snapshot with atomic file replacement.
- Temporary prototype buttons for pausing, advancing time, feeding, selling a milk lot and placing another barn.

## Explicitly not complete

- Animal meshes are primitive low-poly placeholders, not realistic breed-specific production models or rigged animations.
- Prototype save/load writes a local JSON snapshot under Unity's persistent data path; it is not yet the authoritative SQLite save-slot system.
- Feed stock, ration history and finance transaction history are not included in the prototype snapshot; loading rebuilds the cash balance and resets the temporary feed workbench session.
- Prototype cash/feed/sales buttons are temporary in-memory demonstrations and are not connected to SQLite.
- Save slots and the persistence library are implemented in the .NET domain repository, but Unity runtime integration and SQLite native provider packaging remain open.
- Animal selection is session-only; the care-check flag is included in the local prototype snapshot but is still only a manual annotation, not a persisted health assessment or biological health simulation.
- No final art, audio, pathfinding, worker AI, construction placement validation, full UI, or optimized player build is included yet.

The domain and species packages are shared from src/LD.Core and src/LD.Species; do not copy those sources into Assets.
