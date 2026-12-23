# Unity Editor validation: cattle vertical slice

The repository contains a reproducible Blender source-to-FBX pipeline and static CI checks. The following Unity Editor validation is a separate gate because GitHub's domain/asset CI does not run a licensed Unity Editor.

## Editor baseline

- Unity Editor: **6000.0.0f1** (see UnityProject/ProjectSettings/ProjectVersion.txt)
- Universal Render Pipeline: **17.0.3**
- Project path: **UnityProject**

Open the project once in Unity Hub and allow Package Manager to resolve URP 17.0.3. The Editor builder creates the URP renderer/pipeline assets, converts cattle FBX materials to URP/Lit, builds the three-LOD cattle prefab, and creates a neutral look-development scene.

## One-command batch validation

Windows PowerShell example:

    & "C:\Program Files\Unity\Hub\Editor\6000.0.0f1\Editor\Unity.exe" -batchmode -nographics -projectPath "$PWD\UnityProject" -executeMethod "LivestockDynasty.UnityPrototype.Editor.CattleVerticalSliceBatchValidator.BuildAndValidateForBatchMode" -quit -logFile "$env:TEMP\livestock-dynasty-cattle-validation.log"
    if ($LASTEXITCODE -ne 0) { throw "Unity cattle vertical slice validation failed" }

Linux example:

    /path/to/Unity/6000.0.0f1/Editor/Unity -batchmode -nographics -projectPath "$PWD/UnityProject" -executeMethod LivestockDynasty.UnityPrototype.Editor.CattleVerticalSliceBatchValidator.BuildAndValidateForBatchMode -quit -logFile /tmp/livestock-dynasty-cattle-validation.log

The run must end with:

    LIVESTOCK_DYNASTY_CATTLE_VERTICAL_SLICE_VALIDATION:PASS

The validator builds and checks:
- URP is active for the default and current quality settings.
- Cattle prefab contains exactly three LOD levels.
- Every LOD material uses URP/Lit and has a base-colour texture.
- Hero LOD0 retains a normal map.
- The lookdev scene contains the production cattle prefab, camera, ground, key/fill/rim lights, and reflection probe.
- The lookdev scene is saved at Assets/Scenes/CattleURPLookDev.unity.

## Acceptance boundary

A successful batch validation confirms Editor import/build and structural material assignment. It does **not** replace a human visual review of the scene in the Game/Scene view, runtime animation playback, or a player-build smoke test. Record the Unity Editor version, log, and screenshots when that review is performed.
