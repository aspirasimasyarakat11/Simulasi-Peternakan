# 3D Animal Asset Production Pipeline

Status: production specification; no production animal asset is claimed complete.
Target client: Unity 6 LTS, URP, PC.
Reference quality direction: grounded, detailed agricultural simulation; avoid stylized/cartoon proportions.

## 1. Asset identity and evidence

Every production animal prefab must have a matching visual-profile record containing:
- stable species code;
- breed/line ID only when supported by the breed catalogue;
- sex and life-stage variant;
- phenotype descriptor references and their evidence status;
- source asset version, authoring tool/version, export date, and review status;
- mesh, rig, material, animation controller, and LOD references.

A breed label alone does not justify a unique coat, horn, ear, body, or performance trait. Use sourced phenotype descriptors. When the catalogue has no supported trait, use a neutral species-level visual and mark the breed variation as unrepresented. Never synthesize breed-specific markings from an unverified genotype.

## 2. Coordinate, scale, and naming conventions

- Unity units are metres; animal feet/hooves contact the ground plane at local Y=0.
- Local +Z is forward, +Y is up, and +X is the animal's left side.
- Root pivot is centered on the ground plane beneath the animal's body, not at the mesh origin of an arbitrary DCC object.
- Apply object transforms before export; avoid negative scale and unapplied rotation.
- Preserve real-world scale from a cited breed/age/sex reference when one exists. Unknown size is represented as a documented art assumption, not biological evidence.
- Names use `LD_<species>_<breed-or-neutral>_<sex>_<life-stage>_<asset-version>`.
- Mesh objects, armatures, materials, animation clips, and texture maps use stable descriptive names; no default `Cube`, `Sphere`, or `Armature` names in production assets.

## 3. Mesh and anatomy quality gates

- Build a coherent animal silhouette before surface detail. Validate torso depth/length, shoulder and hip placement, neck/head proportions, muzzle, limbs, joints, hooves/feet, tail, and species-specific appendages against reference imagery.
- Use deformation-friendly edge flow around shoulders, elbows, carpi, hips, stifles, hocks, fetlocks, neck base, jaw, and other animated regions.
- Avoid intersecting primitive parts, visibly disconnected seams, paper-thin surfaces, non-manifold geometry, flipped normals, and needless hidden polygons.
- Keep eyes, nostrils, mouth, ears, horns/antlers when applicable, udder/teats, claws/hooves, comb/wattle, bill, wool/fleece, bristles, mane, and tail as intentional geometry or controlled material detail.
- Fur, wool, feathers, and hair should use a species-appropriate strategy (mesh clumps, cards, shader detail, or groom baked to cards) chosen against the PC performance budget. Do not use a generic inflated-sphere coat as final art.
- Validate neutral pose, silhouette at gameplay distance, close inspection distance, and deformation at extreme joint poses.

## 4. UVs, materials, and textures

- Use non-overlapping UVs for unique texture sets; use mirrored UVs only where asymmetry is not required.
- Use URP-compatible physically based materials. Author base colour, normal, and metallic/smoothness data with consistent colour-space and channel conventions.
- Hooves, horn, beak, muzzle, skin, coat, fleece, feathers, eyes, and wet surfaces need distinct material response; do not use one glossy material for the whole animal.
- Use restrained natural colour variation and breakup at the correct scale. Avoid procedural noise that reads as plastic, camouflage, or painted cartoon spots.
- Texture resolution is selected by screen-space importance and asset reuse; inspect mipmaps and compression in Unity. Close-inspection hero animals may receive higher-resolution sets than distant background stock.
- Test under direct daylight, overcast daylight, barn interior, and evening lighting. Base colour must not depend on one scene light setup.

## 5. Rig and animation contract

Each animal has a species-appropriate skeleton, not a single generic quadruped skeleton for all seven species.

Shared requirements where anatomically applicable:
- root and body control;
- spine sections with appropriate flexibility;
- neck and head controls;
- front and hind limb joint chains;
- tail controls;
- jaw and ear controls where visible;
- foot/hoof or paw contact controls.

Species-specific rig differences:
- **Cattle:** four-legged ungulate gait, head/neck, tail, ears, jaw, cloven hooves; optional udder deformation for relevant dairy females.
- **Chicken:** bipedal bird gait, wings, tail feathers, neck/head, beak, comb/wattle where present, feet and toe articulation.
- **Goat:** four-legged ungulate gait, flexible neck, ears, tail, beard and horn variants where supported.
- **Sheep:** four-legged ungulate gait, fleece silhouette and deformation, ears, tail, muzzle; fleece must not obscure limb articulation.
- **Pig:** four-legged gait, flexible snout/head, ears, jaw, tail, cloven feet; body deformation should support realistic weight distribution.
- **Domestic duck:** waterfowl biped gait, webbed feet, wings, tail, flexible neck, bill and head; swimming is a separate animation set if water gameplay is enabled.
- **Horse:** four-legged gait with distinct walk/trot/canter/gallop cycles, neck/head, ears, jaw, tail, mane, and hoof contact.

Minimum animation set for the first cattle vertical slice:
- idle with subtle breathing and weight shifts;
- walk with contact-correct foot placement;
- start/stop and turn;
- graze/eat and drink;
- head look/ear response;
- simple reaction to player proximity.

Clips must be authored at a consistent frame rate and root-motion policy. State transitions must not cause foot sliding, snapping, or abrupt pose pops. Additional species clips are specified separately rather than copied from cattle.

## 6. LOD and runtime performance

- Provide at least a hero LOD and progressively simplified distant LODs for production herd assets.
- Preserve silhouette, eye placement, hoof/foot shape, and major coat markings at distance; remove hidden microdetail first.
- Use mesh/material instancing where compatible. Avoid unique material instances per animal unless phenotype variation requires them.
- Keep texture memory, skinned-mesh bone counts, draw calls, and animation update cost visible in profiling.
- Test representative herd sizes on the minimum target PC, not only one hero animal.
- Use culling and animation update throttling for distant animals while retaining simulation accuracy in the domain layer.

## 7. Unity import and prefab validation

A production prefab is not accepted until it:
- imports without errors in the agreed Unity 6 editor version;
- uses URP-compatible materials and correct texture assignments;
- has a valid root transform, renderer bounds, colliders, rig/avatar, and animator;
- contains the required clips and state transitions for its species;
- includes LODs and sensible shadow settings;
- can be instantiated, selected, inspected, saved, and restored without losing its permanent animal identity;
- does not own or calculate biological state; Unity displays state received from domain/application services.

## 8. Review checklist and completion definition

Reviewers record pass/fail plus notes for:
1. evidence and breed/phenotype scope;
2. silhouette and anatomy;
3. topology and deformation;
4. UV and material quality;
5. rig and animation quality;
6. Unity import and prefab integrity;
7. LOD/performance;
8. close-up and gameplay-distance presentation.

A species visual asset is **production-ready** only when all applicable gates pass in Unity. A render, concept image, procedural placeholder, or unrigged mesh is reference/blockout material, not a completed production asset.

## 9. First vertical-slice scope

Cattle is the first art-pipeline proof. It must include one clearly identified breed/line only where the evidence-backed visual catalogue supports it, a neutral fallback variant, one adult body, the minimum animation set, and a Unity inspection loop. Once the cattle pipeline is validated, adapt the skeleton, materials, and animation requirements independently for chicken, goat, sheep, pig, duck, and horse.

## 10. First cattle source asset and reproducible ingestion

A pinned CC0 source candidate is registered in `docs/assets/cattle_dairy_source_unassigned_v2.json`:
- Source page: https://tevy.dev/models/dairy-cow
- Version: v2, with separate LOD0/LOD1/LOD2 GLB downloads.
- Published source facts: 24,480 / 7,000 / 900 triangles; idle, graze, trot and walk clips; 1.45 m shoulder height.
- License: CC0 1.0.
- The source calls it a dairy cow but does not identify a registered breed. Its visual asset ID therefore has `breed_id: null`; it must not be assigned to Holstein, Bali, PO, or Madura without a separate visual review and supported mapping.

The Blender 5.3+ ingestion script is `tools/blender/import_cc0_cattle_vertical_slice.py`. It downloads the pinned source versions, calculates SHA-256 hashes, checks GLB signatures, clears hidden objects between imports, excludes one unbound source helper sphere per LOD, requires matching armature bone names, verifies idle/graze/trot/walk on LOD0, measures evaluated mesh bounds, grounds/centers all LODs, and enforces a 5 cm LOD-bounds tolerance before exporting FBX. The real Blender 5.3.0 build passed in GitHub Actions; all three FBX files and a portable provenance manifest are now committed to UnityProject. A Unity Editor builder is ready to assemble the imported FBX LODs into one LODGroup prefab and rebind lower-LOD bones to the hero skeleton. Unity Editor import, prefab/controller generation, runtime animation, and visual review are not yet verified.
