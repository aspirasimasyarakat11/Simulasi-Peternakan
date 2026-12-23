# Cattle vertical-slice source asset

The first cattle pipeline asset is registered as **Dairy Cow — source breed unassigned**.

- Source: https://tevy.dev/models/dairy-cow
- Pinned version: v2
- License: CC0 1.0
- Published asset facts: LOD0 24,480 triangles, LOD1 7,000, LOD2 900; idle, graze, trot and walk animations.
- The source describes a black-and-white dairy cow, polled variant, udder, dewlap and short hair. It does not identify a registered breed.
- Do not bind it to Holstein, Bali, PO, Madura or another breed until an evidence-backed visual review supports the mapping.

## Import

Use Blender 5.3 or newer with both meshopt and KTX2/BasisU glTF support, then run from the repository root:

```bash
blender --background --python tools/blender/import_cc0_cattle_vertical_slice.py -- --output-root .
```

The script downloads pinned GLB files, validates the GLB header, requires matching armature bone names across all LODs, centers each LOD on X/Z and grounds the pivot at Y=0, verifies idle/graze/trot/walk clips on LOD0, exports FBX files to Unity's Art/Cattle/Imported folder, and writes a SHA-256/source report under tools/blender/generated.

The script deliberately fails rather than silently accepting mismatched LOD skeletons or missing hero animation clips. A dedicated GitHub Actions workflow (`.github/workflows/cattle-asset-build.yml`) downloads the official Blender 5.3.0 archive, verifies its SHA-256 checksum, executes the real GLB-to-FBX build, validates the generated files and provenance manifest, and uploads the outputs as a 14-day CI artifact. After the workflow runs successfully on `main`, a separate trusted `workflow_run` publisher validates the artifact and commits the three FBX files into `UnityProject/Assets/Art/Cattle/Imported` plus the portable manifest into `docs/assets/generated`. After export and Unity import, run Livestock Dynasty → Build Cattle Vertical Slice Prefab; the Editor builder rebinds lower-LOD skin bones to the hero skeleton, validates idle/graze/trot/walk clips, and creates an LODGroup prefab under `Assets/Resources/Animals/Cattle`, generates a looping Animator Controller with Idle, Graze, Walk and Trot states, and exposes a presentation-state API on the Unity animal actor. The prototype uses the prefab automatically for female cattle when available; the primitive placeholder remains as a safe fallback. The simulation must explicitly request presentation activity; the visual controller does not invent animal behaviour or biological state. The generated FBX files, prefab and report are local build artifacts; they are not committed to the repository by this source-only change.

## Acceptance status

Registered source asset, reproducible Blender ingestion script, and executable Blender CI build workflow are present. The source uses both EXT_meshopt_compression and KHR_texture_basisu. Blender 5.2 supports meshopt, while KTX2/BasisU import support is documented in Blender 5.3's glTF pipeline notes. The successful Blender 5.3.0 run generated all three FBX LODs and uploaded the validated artifact. After the merged main-branch build, the publisher workflow will place the FBX files into the Unity project automatically. Unity Editor import, prefab/controller generation, runtime state switching, in-game animation, and visual review remain separate acceptance gates. Unity Editor import, prefab/controller creation, runtime state switching, in-game animation, and visual review remain separate acceptance gates.

## First successful Blender export (2026-12-23)

The first successful Blender 5.3.0 build measured 24,560 triangles for LOD0, 7,160 for LOD1, and 1,140 for LOD2 after Blender triangulation. These are measured import counts; the source page's published figures (24,480 / 7,000 / 900) remain source metadata and are not substituted for measured counts. The generated artifact contains three FBX files and a SHA-256 provenance manifest.
