#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace LivestockDynasty.UnityPrototype.Editor
{
    public static class CattleVerticalSliceBatchValidator
    {
        private const string PrefabPath = "Assets/Resources/Animals/Cattle/LD_cattle_dairy_unassigned.prefab";
        private const string ScenePath = "Assets/Scenes/CattleURPLookDev.unity";
        private const string UrpLitShaderName = "Universal Render Pipeline/Lit";

        [MenuItem("Livestock Dynasty/Build and Validate Cattle Vertical Slice")]
        public static void BuildAndValidate()
        {
            CattleVerticalSlicePrefabBuilder.Build();
            CattleUrpLookDevSceneBuilder.Build();
            ValidateGeneratedAssets();
            Debug.Log("Livestock Dynasty cattle vertical slice Editor validation passed.");
        }

        public static void BuildAndValidateForBatchMode()
        {
            try
            {
                BuildAndValidate();
                Debug.Log("LIVESTOCK_DYNASTY_CATTLE_VERTICAL_SLICE_VALIDATION:PASS");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Debug.LogError("LIVESTOCK_DYNASTY_CATTLE_VERTICAL_SLICE_VALIDATION:FAIL");
                EditorApplication.Exit(1);
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool MatrixApproximately(Matrix4x4 left, Matrix4x4 right, float tolerance)
        {
            for (int row = 0; row < 4; row++)
                for (int column = 0; column < 4; column++)
                    if (Mathf.Abs(left[row, column] - right[row, column]) > tolerance)
                        return false;
            return true;
        }

        private static void ValidateGeneratedAssets()
        {
            var pipeline = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null || QualitySettings.renderPipeline != pipeline)
                throw new InvalidOperationException("URP is not active for the default and current quality settings.");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
                throw new InvalidOperationException("The generated cattle prefab is missing.");

            var animalActor = prefab.GetComponent<PrototypeAnimalActor>();
            if (animalActor == null)
                throw new InvalidOperationException("The production cattle prefab must carry its root PrototypeAnimalActor.");

            var lodGroup = prefab.GetComponent<LODGroup>();
            if (lodGroup == null)
                throw new InvalidOperationException("The generated cattle prefab has no LODGroup.");

            var lods = lodGroup.GetLODs();
            if (!IsFinite(lodGroup.size) || lodGroup.size <= 0f ||
                !IsFinite(lodGroup.localReferencePoint.x) ||
                !IsFinite(lodGroup.localReferencePoint.y) ||
                !IsFinite(lodGroup.localReferencePoint.z))
                throw new InvalidOperationException("Cattle LODGroup has invalid reference bounds.");
            if (lodGroup.fadeMode != LODFadeMode.CrossFade || !lodGroup.animateCrossFading)
                throw new InvalidOperationException("Cattle LODGroup must use animated cross-fades.");
            if (lods.Length != 3)
                throw new InvalidOperationException("The cattle prefab must contain exactly three LOD levels.");
            if (!(lods[0].screenRelativeTransitionHeight > lods[1].screenRelativeTransitionHeight &&
                lods[1].screenRelativeTransitionHeight > lods[2].screenRelativeTransitionHeight))
                throw new InvalidOperationException("Cattle LOD transition thresholds must descend from hero to lowest detail.");

            var collider = prefab.GetComponent<CapsuleCollider>();
            if (collider == null || !collider.enabled || collider.direction != 1 ||
                !IsFinite(collider.center.x) || !IsFinite(collider.center.y) || !IsFinite(collider.center.z) ||
                !IsFinite(collider.height) || collider.height <= 0f ||
                !IsFinite(collider.radius) || collider.radius <= 0f ||
                collider.height < collider.radius * 2f)
                throw new InvalidOperationException("Cattle interaction capsule must be enabled, vertical, and have finite positive dimensions.");

            var visualBounds = lods.SelectMany(lod => lod.renderers)
                .Where(renderer => renderer != null)
                .Select(renderer => renderer.bounds)
                .Aggregate((left, right) => { left.Encapsulate(right); return left; });
            var colliderBounds = collider.bounds;
            const float colliderCoverageTolerance = 0.02f;
            if (colliderBounds.min.x > visualBounds.min.x + colliderCoverageTolerance ||
                colliderBounds.max.x < visualBounds.max.x - colliderCoverageTolerance ||
                colliderBounds.min.y > visualBounds.min.y + colliderCoverageTolerance ||
                colliderBounds.max.y < visualBounds.max.y - colliderCoverageTolerance ||
                colliderBounds.min.z > visualBounds.min.z + colliderCoverageTolerance ||
                colliderBounds.max.z < visualBounds.max.z - colliderCoverageTolerance)
                throw new InvalidOperationException("Cattle interaction capsule does not cover the visual bounds of the production LODs.");

            var animators = prefab.GetComponentsInChildren<Animator>(true);
            if (animators.Length != 1 || animators[0].avatar == null ||
                animators[0].runtimeAnimatorController == null || animators[0].applyRootMotion)
                throw new InvalidOperationException("Cattle prefab must contain exactly one configured hero Animator.");
            var controller = animators[0].runtimeAnimatorController as AnimatorController;
            if (controller == null)
                throw new InvalidOperationException("Cattle prefab Animator Controller is not a valid AnimatorController.");
            var states = controller.layers[0].stateMachine.states
                .Select(entry => entry.state.name).ToHashSet(StringComparer.Ordinal);
            foreach (string requiredState in new[] { "Idle", "Graze", "Walk", "Trot" })
            {
                if (!states.Contains(requiredState))
                    throw new InvalidOperationException("Cattle Animator Controller is missing state: " + requiredState);
                var state = controller.layers[0].stateMachine.states
                    .Select(entry => entry.state)
                    .First(candidate => candidate.name == requiredState);
                var clip = state.motion as AnimationClip;
                if (clip == null || clip.length <= 0f)
                    throw new InvalidOperationException("Cattle animation state has no usable clip: " + requiredState);
                var clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
                if (!clipSettings.loopTime)
                    throw new InvalidOperationException("Cattle animation clip is not configured to loop: " + requiredState);
            }

            // The Animator's own hierarchy is the authoritative hero skeleton.
            // Using prefab.transform.root here would also include unbound source
            // skeletons from lower LOD imports and could mask a failed bone rebind.
            var activityParameter = controller.parameters
                .SingleOrDefault(parameter => parameter.name == "Activity");
            if (activityParameter == null || activityParameter.type != AnimatorControllerParameterType.Int)
                throw new InvalidOperationException("Cattle Animator Controller requires an integer Activity parameter.");

            var anyStateTransitions = controller.layers[0].stateMachine.anyStateTransitions;
            var expectedActivities = new[]
            {
                new { Name = "Idle", Value = 0 },
                new { Name = "Graze", Value = 1 },
                new { Name = "Walk", Value = 2 },
                new { Name = "Trot", Value = 3 }
            };
            foreach (var activity in expectedActivities)
            {
                bool hasValidTransition = anyStateTransitions.Any(transition =>
                    transition.destinationState != null &&
                    transition.destinationState.name == activity.Name &&
                    !transition.hasExitTime &&
                    !transition.canTransitionToSelf &&
                    transition.duration > 0f && transition.duration <= 0.5f &&
                    transition.conditions.Any(condition =>
                        condition.parameter == "Activity" &&
                        condition.mode == AnimatorConditionMode.Equals &&
                        Mathf.Abs(condition.threshold - activity.Value) < 0.001f));
                if (!hasValidTransition)
                    throw new InvalidOperationException("Cattle Animator Controller has no valid Activity transition to: " + activity.Name);
            }

            var heroBones = new System.Collections.Generic.HashSet<Transform>(
                animators[0].transform.GetComponentsInChildren<Transform>(true));

            for (int lodIndex = 0; lodIndex < lods.Length; lodIndex++)
            {
                var lod = lods[lodIndex];
                if (lod.renderers == null || lod.renderers.Length == 0)
                    throw new InvalidOperationException("A cattle LOD has no renderers.");
                foreach (var renderer in lod.renderers)
                {
                    if (renderer == null || renderer.sharedMaterials == null || renderer.sharedMaterials.Length == 0)
                        throw new InvalidOperationException("A cattle LOD renderer or material slot is missing.");
                    foreach (var material in renderer.sharedMaterials)
                    {
                        if (material == null || material.shader == null || material.shader.name != UrpLitShaderName)
                            throw new InvalidOperationException("A cattle material is not URP/Lit.");
                        if (!material.HasProperty("_BaseMap") || material.GetTexture("_BaseMap") == null)
                            throw new InvalidOperationException("A cattle URP/Lit material has no base-colour texture.");
                    }
                    var skinned = renderer as SkinnedMeshRenderer;
                    if (skinned == null || skinned.sharedMesh == null || skinned.bones == null ||
                        skinned.bones.Length == 0 || skinned.sharedMesh.bindposes.Length != skinned.bones.Length)
                        throw new InvalidOperationException("Every cattle LOD must have a skinned mesh with matching bone and bind-pose counts.");
                    if (skinned.bones.Any(bone => bone == null || !heroBones.Contains(bone)))
                        throw new InvalidOperationException("A cattle LOD references a bone outside the authoritative hero skeleton.");
                    string meshAssetPath = AssetDatabase.GetAssetPath(skinned.sharedMesh);
                    if (lodIndex > 0 && !meshAssetPath.StartsWith("Assets/Art/Cattle/ReboundMeshes/", StringComparison.Ordinal))
                        throw new InvalidOperationException("A lower cattle LOD mesh does not use a generated hero-rig rebound mesh asset.");
                    var bindposes = skinned.sharedMesh.bindposes;
                    for (int boneIndex = 0; boneIndex < skinned.bones.Length; boneIndex++)
                    {
                        Matrix4x4 expectedBindpose = skinned.bones[boneIndex].worldToLocalMatrix *
                            skinned.transform.localToWorldMatrix;
                        if (!MatrixApproximately(bindposes[boneIndex], expectedBindpose, 0.001f))
                            throw new InvalidOperationException("A cattle LOD bind pose is not recalculated against the hero skeleton: " + skinned.name);
                    }
                    if (skinned.rootBone != null && !heroBones.Contains(skinned.rootBone))
                        throw new InvalidOperationException("A cattle LOD root bone is outside the authoritative hero skeleton.");
                }
            }

            bool heroHasNormalMap = lods[0].renderers
                .SelectMany(renderer => renderer.sharedMaterials)
                .Any(material => material.HasProperty("_BumpMap") && material.GetTexture("_BumpMap") != null);
            if (!heroHasNormalMap)
                throw new InvalidOperationException("The cattle hero LOD0 has no normal map.");

            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
                throw new InvalidOperationException("The cattle URP lookdev scene is not the active saved scene.");

            var sceneCattle = GameObject.Find("Cattle_LookDev_Hero");
            if (sceneCattle == null || sceneCattle.GetComponent<LODGroup>() == null)
                throw new InvalidOperationException("The lookdev scene does not contain the production cattle prefab.");

            if (GameObject.Find("LD_LookDev_Camera") == null ||
                GameObject.Find("LD_LookDev_Ground") == null ||
                GameObject.Find("LD_LookDev_Key") == null ||
                GameObject.Find("LD_LookDev_Fill") == null ||
                GameObject.Find("LD_LookDev_Rim") == null ||
                GameObject.Find("LD_LookDev_ReflectionProbe") == null)
                throw new InvalidOperationException("The lookdev scene is missing its camera, ground, lighting, or reflection probe.");

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
                throw new InvalidOperationException("The cattle URP lookdev scene asset was not saved.");

            var lookDevCamera = GameObject.Find("LD_LookDev_Camera").GetComponent<Camera>();
            if (lookDevCamera == null || lookDevCamera.tag != "MainCamera" ||
                lookDevCamera.fieldOfView < 35f || lookDevCamera.fieldOfView > 50f ||
                lookDevCamera.nearClipPlane <= 0f || lookDevCamera.farClipPlane <= lookDevCamera.nearClipPlane ||
                !lookDevCamera.allowHDR)
                throw new InvalidOperationException("The cattle lookdev camera is missing or has invalid framing/render settings.");

            var keyLight = GameObject.Find("LD_LookDev_Key").GetComponent<Light>();
            if (keyLight == null || keyLight.type != LightType.Directional ||
                keyLight.shadows != LightShadows.Soft || keyLight.intensity <= 0f ||
                keyLight.shadowStrength <= 0f || keyLight.shadowStrength > 1f)
                throw new InvalidOperationException("The cattle lookdev key light must provide directional soft shadows.");

            foreach (string fillName in new[] { "LD_LookDev_Fill", "LD_LookDev_Rim" })
            {
                var fill = GameObject.Find(fillName).GetComponent<Light>();
                if (fill == null || fill.type != LightType.Point || fill.intensity <= 0f || fill.range <= 0f)
                    throw new InvalidOperationException("The cattle lookdev fill/rim light is invalid: " + fillName);
            }

            var reflectionProbe = GameObject.Find("LD_LookDev_ReflectionProbe").GetComponent<ReflectionProbe>();
            if (reflectionProbe == null || reflectionProbe.mode != ReflectionProbeMode.Realtime ||
                reflectionProbe.resolution < 64 || reflectionProbe.intensity <= 0f)
                throw new InvalidOperationException("The cattle lookdev reflection probe is missing or disabled.");

            var groundRenderer = GameObject.Find("LD_LookDev_Ground").GetComponent<Renderer>();
            if (groundRenderer == null || groundRenderer.sharedMaterial == null ||
                groundRenderer.sharedMaterial.shader == null ||
                groundRenderer.sharedMaterial.shader.name != UrpLitShaderName)
                throw new InvalidOperationException("The cattle lookdev ground must use a URP/Lit material.");

            if (RenderSettings.ambientMode != AmbientMode.Trilight ||
                RenderSettings.reflectionIntensity <= 0f)
                throw new InvalidOperationException("The cattle lookdev scene must use configured ambient and reflection lighting.");

            AssetDatabase.SaveAssets();
        }
    }
}
#endif
