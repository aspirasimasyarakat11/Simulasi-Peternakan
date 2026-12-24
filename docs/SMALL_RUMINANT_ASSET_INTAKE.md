# Small-ruminant source asset intake

## Candidate source

The goat and sheep source models are offered by [Vinish.Dev – Farm Animals](https://vinish.dev/free-3d-models/farm-animals) under **Creative Commons Attribution 4.0 International (CC BY 4.0)**. The source page describes rigged models with animation clips. Re-check the source page and bundled credit file at each intake.

Direct source files:
- Goat: https://vinish-models.pages.dev/farm-animals/goat.glb
- Sheep: https://vinish-models.pages.dev/farm-animals/sheep.glb

## Reproducible validation

Run **Actions → Validate small-ruminant source assets → Run workflow**. The workflow downloads both GLB files and checks GLB 2.0 structure, declared file length, JSON chunk, presence of nodes and meshes, and expected named animation clips. It publishes the source models and a JSON validation report as a 14-day workflow artifact.

Expected clips:
- Goat: Idle, Walk, Trot, Gallop, Graze, Rear
- Sheep: Idle, Walk, Trot, Gallop, Graze

This validator does not prove rig retargeting, animation playback quality, or final production suitability.

## Unity import is a separate gate

The current Unity package manifest does not include glTFast. Do not copy these files into production prefabs or treat them as Unity-imported assets yet. Before integration:

1. Select and pin an approved Unity GLB importer/version (or convert through a reproducible Blender pipeline).
2. Import into a dedicated source-art folder and preserve original attribution and license text.
3. Inspect skeleton hierarchy, bind pose, scale, forward axis, root motion, clip looping, and deformation in Unity.
4. Create species prefabs with colliders, Animator controllers, material assignments, and LODs.
5. Capture Editor/Play Mode evidence and record polygon, texture-memory, and draw-call budgets.
6. Review the visual result against the realistic Farming Simulator-inspired art direction; replace the models if quality is insufficient.

## Attribution

Credit the original creator/source as required by CC BY 4.0 and retain any attribution supplied inside the downloaded archive (including its CREDITS.txt, if present). Record the exact asset source, license, retrieval date, and modifications in the game's third-party notices before redistribution.
