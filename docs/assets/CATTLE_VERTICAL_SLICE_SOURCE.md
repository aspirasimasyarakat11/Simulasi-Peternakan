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

The script downloads pinned GLB files, validates the GLB header and source hashes, requires matching 29-bone skeletons across all LODs, removes hidden objects left by prior imports, excludes the source's single unparented/unmaterialed/unskinned Icosphere helper per LOD, and measures evaluated mesh geometry. It centers each visual LOD on X/Z, grounds the pivot at Y=0, requires the three LOD bounds to remain within 5 cm of LOD0, verifies idle/graze/trot/walk clips on LOD0, exports FBX files to Unity's Art/Cattle/Imported folder, and writes a portable SHA-256/source report.

A dedicated GitHub Actions workflow downloads the official Blender 5.3.0 archive, verifies its SHA-256 checksum, executes the real GLB-to-FBX build, validates provenance, skeleton, pivot, LOD bounds, animation set and published triangle counts, and uploads a CI artifact. A trusted `workflow_run` publisher then commits the three FBX files into `UnityProject/Assets/Art/Cattle/Imported` and the portable manifest into `docs/assets/generated`.

After the FBX files are present in Unity, run Livestock Dynasty → Build Cattle Vertical Slice Prefab. The Editor builder rebinds lower-LOD skin bones to the hero skeleton, validates idle/graze/trot/walk clips, and creates an LODGroup prefab under `Assets/Resources/Animals/Cattle`, plus a looping Animator Controller with Idle, Graze, Walk and Trot states. The animal actor exposes an explicit presentation-state API. The prototype uses the prefab automatically for female cattle when available; the primitive placeholder remains a safe fallback. The inspection panel exposes Idle/Graze/Walk/Trot preview controls for rigged animals, clearly labelled presentation-only; they do not alter simulated movement or biology. The simulation must explicitly request presentation activity; the visual controller does not invent animal behaviour or biological state. The Editor prefab builder reloads the saved asset and checks LOD count/order, renderer/material references, shared skeleton bones, Animator/controller states and collider. Static CI checks this validation code but does not execute Unity Editor. FBX files and the source manifest are committed; the Unity-generated prefab/controller and visual-review record are still pending.

## Acceptance status

Blender 5.3.0 export is complete and the three generated FBX files are committed to the Unity project. The source uses both `EXT_meshopt_compression` and `KHR_texture_basisu`; the pinned Blender 5.3.0 build successfully imports both. The manifest confirms matching skeletons, grounded/centered pivots, LOD bounds within 5 cm, the required animation actions, and triangle counts matching the source's published visual-mesh counts. Unity Editor import, prefab/controller generation, runtime state switching, in-game animation, and visual review remain separate acceptance gates.

## First successful Blender export (2026-12-23)

The validated Blender 5.3.0 build measured 24,480 triangles for LOD0, 7,000 for LOD1, and 900 for LOD2 after excluding one unbound helper sphere per LOD. The visual mesh bounds are 0.751 × 2.518 × 1.492 m (LOD0), 0.753 × 2.519 × 1.493 m (LOD1), and 0.763 × 2.525 × 1.498 m (LOD2). Maximum per-axis LOD0-to-LOD2 difference is approximately 1.21 cm, within the 5 cm acceptance tolerance. The main-branch build and automatic publisher both completed successfully; see [Cattle Asset Build](https://github.com/aspirasimasyarakat11/Simulasi-Peternakan/actions/runs/51353618829) and [Publish Generated Cattle Assets](https://github.com/aspirasimasyarakat11/Simulasi-Peternakan/actions/runs/51353764699).

### PBR material ingestion audit
The pinned Blender ingestion now records per-LOD material diagnostics: Principled BSDF presence, base-colour/normal/metallic/roughness texture links, and the corresponding scalar/vector factors. The build gate rejects missing material assignments or materials without a Principled BSDF. Texture-link counts are reported for review; a base-colour texture on LOD0 is recorded but is not yet treated as a hard acceptance gate until the source material has been visually reviewed in Unity.


The main-branch publisher independently rechecks the PBR diagnostics before copying FBX files and the generated manifest into the repository. This prevents a malformed or incomplete build artifact from being published even if the asset-build workflow's earlier validation is accidentally weakened.


### Reproducible visual review render
The Blender ingestion workflow now produces a neutral 1600×900 studio render of the textured LOD0 in its idle pose, with a ground plane, key/fill/rim lighting, and AgX colour management. The PNG is checked for size and safe path, included in the CI artifact, and published alongside the FBX files and provenance manifest as `docs/assets/generated/cattle_lod0_studio_preview.png`. This is a source-model preview, not yet a Unity in-game screenshot or visual acceptance sign-off.


#### Current source-model render

![Cattle dairy LOD0 studio preview](generated/cattle_lod0_studio_preview.png)


The source uses the glTF KHR_texture_basisu extension. Blender 5.3 exposes KTX2 import as an opt-in importer setting, so the pipeline explicitly enables it rather than relying on the default-off setting. The studio render acts as a visual check that the texture decode path is actually working.


The source GLB stores compressed images inside BIN bufferViews. Before import, the pipeline now safely unpacks those image bufferViews into separate files (including `.ktx2`) and writes a temporary external-buffer glTF package. This routes KTX2 through Blender 5.3's KTX file decoder instead of asking the generic packed-image loader to interpret raw KTX2 bytes.


The PBR gate now verifies that connected base-colour and hero-LOD normal images actually decoded into non-empty Blender image buffers, not merely that image nodes exist. Per-image diagnostics include dimensions, file format, packed state, and load status. The studio preview is retained as a visual cross-check.


### FBX texture payload optimization (2026-12-23)
The pinned source decodes PBR maps into OpenEXR image buffers. To avoid embedding tens of megabytes of EXR data per LOD, the Blender ingestion creates packed PNG copies of the imported material images for FBX embedding. Source GLBs and their recorded SHA-256 hashes remain unchanged. The manifest records source/output format, dimensions, packed state, byte size, color space, and SHA-256 for each converted map. PNG uses lossless compression, while conversion to the standard 8-bit PNG representation may quantize higher-precision source buffers; the studio render and subsequent Unity material review remain required visual acceptance gates.


The first verified compact export reduced the FBX payloads to **6.74 MB (LOD0), 1.56 MB (LOD1), and 0.38 MB (LOD2)**, from approximately 86.3 MB, 21.4 MB, and 4.3 MB respectively. The Blender workflow now enforces size ceilings of 10 MB, 3 MB, and 1 MB for the three LODs, in addition to checking that every embedded PBR image is an actual packed PNG. These are file-size acceptance gates, not visual-quality sign-off; Unity import and in-game material review remain pending.


The studio preview now re-imports LOD0 and applies the same packed 8-bit PNG conversion used for FBX export before rendering. It therefore checks the optimized texture representation, rather than rendering the untouched EXR source images. The manifest records the preview texture representation and conversion count. The conversion is explicitly described as lossless PNG compression after 8-bit quantization; the precision tradeoff remains documented.
