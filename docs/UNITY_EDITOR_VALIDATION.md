# Unity Editor validation: cattle vertical slice

The repository contains a reproducible Blender source-to-FBX pipeline and static CI checks. The following Unity Editor validation is a separate gate because the standard GitHub domain/asset CI does not run a licensed Unity Editor. A green static CI run is not evidence that Unity imported the FBX, generated the prefab, or rendered the scene.

## Editor baseline

- Unity Editor: **6000.0.0f1** (see `UnityProject/ProjectSettings/ProjectVersion.txt`)
- Universal Render Pipeline: **17.0.3**
- Project path: `UnityProject`

Open the project once in Unity Hub and allow Package Manager to resolve URP 17.0.3. The Editor builder creates/ensures the URP renderer and pipeline assets, imports the cattle FBX models, converts the cattle materials to URP/Lit, builds the three-LOD skinned prefab and Animator Controller, then creates a neutral look-development scene.

## One-command batch validation

Windows PowerShell example:

    & "C:\Program Files\Unity\Hub\Editor\6000.0.0f1\Editor\Unity.exe" -batchmode -nographics -projectPath "$PWD\UnityProject" -executeMethod "LivestockDynasty.UnityPrototype.Editor.CattleVerticalSliceBatchValidator.BuildAndValidateForBatchMode" -quit -logFile "$env:TEMP\livestock-dynasty-cattle-validation.log"
    if ($LASTEXITCODE -ne 0) { throw "Unity cattle vertical slice validation failed" }

Linux example:

    /path/to/Unity/6000.0.0f1/Editor/Unity -batchmode -nographics -projectPath "$PWD/UnityProject" -executeMethod LivestockDynasty.UnityPrototype.Editor.CattleVerticalSliceBatchValidator.BuildAndValidateForBatchMode -quit -logFile /tmp/livestock-dynasty-cattle-validation.log

The run must exit with code 0 and contain:

    LIVESTOCK_DYNASTY_CATTLE_VERTICAL_SLICE_VALIDATION:PASS

A failure must exit non-zero and contain:

    LIVESTOCK_DYNASTY_CATTLE_VERTICAL_SLICE_VALIDATION:FAIL

The command invokes the combined builder/validator. It creates these generated assets:

- `Assets/Resources/Animals/Cattle/LD_cattle_dairy_unassigned.prefab`
- `Assets/Resources/Animals/Cattle/LD_Cattle.controller`
- `Assets/Scenes/CattleURPLookDev.unity`
- Generated lower-LOD rebound meshes under `Assets/Art/Cattle/ReboundMeshes/`

## Automated Editor acceptance checks

The validator checks:

- URP is active for both the default render pipeline and current quality settings.
- The cattle prefab has exactly three LOD levels, descending transition thresholds, valid reference bounds, and animated cross-fades.
- Every LOD renderer has a skinned mesh, valid URP/Lit materials and base-colour textures.
- LOD1/LOD2 skinning is rebound to the hero LOD0 skeleton; bone references and recalculated bind poses are checked.
- Hero LOD0 retains a normal map.
- Exactly one configured hero Animator has an Avatar and Animator Controller with looping Idle, Graze, Walk and Trot clips.
- The integer `Activity` parameter has valid Any State transitions to each required presentation state.
- The interaction capsule is enabled, vertical, finite, positive-sized, and covers the combined visible bounds of the production LOD renderers.
- The saved lookdev scene contains the production cattle prefab, Main Camera, ground, directional soft-shadow key light, fill/rim lights, and reflection probe.
- Camera framing/HDR, light settings, ambient Trilight mode, reflection intensity, and ground URP/Lit material are configured.
- The lookdev scene is saved at `Assets/Scenes/CattleURPLookDev.unity`.

## Acceptance boundary and evidence to retain

A successful batch validation confirms Unity Editor asset import/build and the structural checks above. It does **not** establish that the animal looks realistic, deforms well in motion, or performs acceptably in a player build.

After the batch run:

1. Open `Assets/Scenes/CattleURPLookDev.unity` in Unity and inspect the animal from front, side, rear and close-up angles.
2. Enter Play Mode and exercise Idle/Graze/Walk/Trot; inspect deformation at shoulders, hips, knees, neck and jaw.
3. Move the camera across LOD transition distances and inspect for popping, silhouette changes, texture loss and shadow artifacts.
4. Test selection/collider coverage from multiple angles and verify that the production cattle prefab is spawned for the intended cattle actor.
5. Build a PC development player, launch it on the target hardware, and check startup, animation, selection, persistence and frame-time/memory using the Unity Profiler.

Record the Unity Editor version, full batch log, screenshots of the lookdev scene, Play Mode observations, player-build result and profiler capture. Do not mark the cattle visual slice complete until these human/runtime gates are reviewed. Supply Unity licensing only through a local/CI environment; never commit license files or credentials.
