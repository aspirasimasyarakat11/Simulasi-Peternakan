#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LivestockDynasty.UnityPrototype.Editor
{
    /// <summary>
    /// Builds a Unity LODGroup prefab from the FBX files produced by the pinned
    /// Blender ingestion pipeline. Lower-LOD skin weights are rebound by bone name
    /// to the hero LOD skeleton so one Animator drives every level.
    /// </summary>
    public static class CattleVerticalSlicePrefabBuilder
    {
        private const string Lod0Path = "Assets/Art/Cattle/Imported/LD_cattle_dairy_unassigned_LOD0.fbx";
        private const string Lod1Path = "Assets/Art/Cattle/Imported/LD_cattle_dairy_unassigned_LOD1.fbx";
        private const string Lod2Path = "Assets/Art/Cattle/Imported/LD_cattle_dairy_unassigned_LOD2.fbx";
        private const string PrefabPath = "Assets/Resources/Animals/Cattle/LD_cattle_dairy_unassigned.prefab";
        private const string ControllerPath = "Assets/Resources/Animals/Cattle/LD_Cattle.controller";
        private const string SettingsFolder = "Assets/Settings";
        private const string RendererDataPath = "Assets/Settings/LD_UniversalRenderer.asset";
        private const string PipelineAssetPath = "Assets/Settings/LD_UniversalRenderPipeline.asset";
        private const string MaterialFolder = "Assets/Art/Cattle/Materials";
        private const string ReboundMeshFolder = "Assets/Art/Cattle/ReboundMeshes";
        private const string UrpLitShaderName = "Universal Render Pipeline/Lit";

        [MenuItem("Livestock Dynasty/Build Cattle Vertical Slice Prefab")]
        public static void Build()
        {
            EnsureUrpPipeline();
            EnsureFolder(ReboundMeshFolder);
            string meshBuildFolder = ReboundMeshFolder + "/Build_" + Guid.NewGuid().ToString("N");
            EnsureFolder(meshBuildFolder);
            var lod0Asset = LoadModel(Lod0Path, true);
            var lod1Asset = LoadModel(Lod1Path, false);
            var lod2Asset = LoadModel(Lod2Path, false);
            ValidateHeroAnimations(Lod0Path);

            GameObject root = new GameObject("LD_cattle_dairy_unassigned");
            // Keep the production visual prefab self-contained: runtime identity,
            // selection and presentation animation are owned by its root actor.
            root.AddComponent<PrototypeAnimalActor>();
            try
            {
                var lod0 = PrefabUtility.InstantiatePrefab(lod0Asset) as GameObject;
                if (lod0 == null) throw new InvalidOperationException("Could not instantiate cattle LOD0.");
                lod0.name = "LOD0_Hero";
                lod0.transform.SetParent(root.transform, false);

                var animator = lod0.GetComponentInChildren<Animator>(true);
                if (animator == null || animator.avatar == null)
                    throw new InvalidOperationException("LOD0 must contain a valid Animator and Avatar.");
                animator.applyRootMotion = false;
                animator.runtimeAnimatorController = BuildAnimatorController(Lod0Path);

                var boneMap = BuildBoneMap(lod0.transform);
                var lod0Renderers = lod0.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (lod0Renderers.Length == 0)
                    throw new InvalidOperationException("LOD0 contains no skinned mesh renderers.");

                var lod1 = CreateLowerLod(lod1Asset, root.transform, "LOD1", boneMap, meshBuildFolder);
                var lod2 = CreateLowerLod(lod2Asset, root.transform, "LOD2", boneMap, meshBuildFolder);

                var group = root.AddComponent<LODGroup>();
                group.fadeMode = LODFadeMode.CrossFade;
                group.animateCrossFading = true;
                group.SetLODs(new[]
                {
                    new LOD(0.60f, lod0Renderers),
                    new LOD(0.25f, lod1),
                    new LOD(0.08f, lod2)
                });
                group.RecalculateBounds();
                ConvertMaterialsToUrp(root);

                var bounds = group.GetLODs().SelectMany(lod => lod.renderers)
                    .Where(renderer => renderer != null)
                    .Select(renderer => renderer.bounds)
                    .Aggregate((left, right) => { left.Encapsulate(right); return left; });
                var collider = root.AddComponent<CapsuleCollider>();
                collider.direction = 1;
                collider.center = root.transform.InverseTransformPoint(bounds.center);
                collider.height = Mathf.Max(0.1f, bounds.size.y);
                collider.radius = Mathf.Max(0.1f, Mathf.Max(bounds.size.x, bounds.size.z) * 0.5f);

                EnsureFolder("Assets/Resources/Animals/Cattle");
                var savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                if (savedPrefab == null)
                    throw new InvalidOperationException("Unity did not save the cattle vertical-slice prefab.");
                ValidateSavedPrefab();
                CleanupOldReboundMeshBuilds(meshBuildFolder);
                Debug.Log("Built and validated cattle vertical-slice prefab: " + PrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }


        [MenuItem("Livestock Dynasty/Setup URP Rendering")]
        public static void SetupUrpRendering()
        {
            EnsureUrpPipeline();
            Debug.Log("Livestock Dynasty URP rendering assets and quality settings are configured.");
        }

        private static UniversalRenderPipelineAsset EnsureUrpPipeline()
        {
            EnsureFolder(SettingsFolder);
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererDataPath);
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineAssetPath);

            if (rendererData == null && pipeline == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.name = "LD_UniversalRenderer";
                AssetDatabase.CreateAsset(rendererData, RendererDataPath);

                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                pipeline.name = "LD_UniversalRenderPipeline";
                AssetDatabase.CreateAsset(pipeline, PipelineAssetPath);
            }
            else if (rendererData == null || pipeline == null)
            {
                throw new InvalidOperationException(
                    "Livestock Dynasty URP settings are incomplete. Both the renderer data and pipeline asset must exist.");
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int originalQuality = QualitySettings.GetQualityLevel();
            string[] qualityNames = QualitySettings.names;
            for (int index = 0; index < qualityNames.Length; index++)
            {
                QualitySettings.SetQualityLevel(index, false);
                QualitySettings.renderPipeline = pipeline;
            }
            if (qualityNames.Length > 0)
                QualitySettings.SetQualityLevel(Mathf.Clamp(originalQuality, 0, qualityNames.Length - 1), false);

            EditorUtility.SetDirty(rendererData);
            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();
            return pipeline;
        }

        /// <summary>
        /// Stable Unity -executeMethod entry point for licensed Editor batch-mode validation.
        /// Unity imports/compiles the project before invoking this method.
        /// </summary>
        public static void BuildForBatchMode()
        {
            try
            {
                Build();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (prefab == null)
                    throw new InvalidOperationException("Batch-mode validation could not load the generated cattle prefab.");
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
                if (controller == null)
                    throw new InvalidOperationException("Batch-mode validation could not load the generated Animator Controller.");

                Debug.Log("LIVESTOCK_DYNASTY_CATTLE_BATCH_VALIDATION:PASS");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Debug.LogError("LIVESTOCK_DYNASTY_CATTLE_BATCH_VALIDATION:FAIL");
                EditorApplication.Exit(1);
            }
        }

        private static GameObject LoadModel(string path, bool importAnimations)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
                throw new InvalidOperationException("Missing imported cattle FBX: " + path +
                    ". Run the Blender ingestion script first.");

            bool changed = importer.animationType != ModelImporterAnimationType.Generic ||
                importer.importAnimation != importAnimations ||
                importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel ||
                importer.materialImportMode != ModelImporterMaterialImportMode.ImportStandard;
            if (changed)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.importAnimation = importAnimations;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.SaveAndReimport();
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null)
                throw new InvalidOperationException("Unity could not load imported cattle model: " + path);
            return model;
        }
        private static AnimatorController BuildAnimatorController(string modelPath)
        {
            EnsureFolder("Assets/Resources/Animals/Cattle");
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
                AssetDatabase.DeleteAsset(ControllerPath);

            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Activity", AnimatorControllerParameterType.Int);
            var stateMachine = controller.layers[0].stateMachine;
            var activities = new[]
            {
                new { Name = "Idle", Token = "idle", Value = 0 },
                new { Name = "Graze", Token = "graze", Value = 1 },
                new { Name = "Walk", Token = "walk", Value = 2 },
                new { Name = "Trot", Token = "trot", Value = 3 }
            };

            AnimatorState idleState = null;
            foreach (var activity in activities)
            {
                var clip = LoadRequiredClip(modelPath, activity.Token);
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);

                var state = stateMachine.AddState(activity.Name);
                state.motion = clip;
                if (activity.Value == 0)
                    idleState = state;

                var transition = stateMachine.AddAnyStateTransition(state);
                transition.hasExitTime = false;
                transition.hasFixedDuration = true;
                transition.duration = 0.18f;
                transition.canTransitionToSelf = false;
                transition.AddCondition(AnimatorConditionMode.Equals, activity.Value, "Activity");
            }

            stateMachine.defaultState = idleState;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static AnimationClip LoadRequiredClip(string modelPath, string token)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(modelPath)
                .OfType<AnimationClip>()
                .FirstOrDefault(candidate =>
                    !candidate.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase) &&
                    candidate.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0);
            if (clip == null)
                throw new InvalidOperationException("Cattle LOD0 is missing animation clip: " + token);
            return clip;
        }

        private static void ValidateHeroAnimations(string path)
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                .Select(clip => clip.name.ToLowerInvariant())
                .ToArray();
            foreach (string required in new[] { "idle", "graze", "trot", "walk" })
            {
                if (!clips.Any(name => name.Contains(required)))
                    throw new InvalidOperationException("Cattle LOD0 is missing required animation clip: " + required);
            }
        }

        private static Dictionary<string, Transform> BuildBoneMap(Transform root)
        {
            var groups = root.GetComponentsInChildren<Transform>(true)
                .GroupBy(transform => transform.name, StringComparer.Ordinal)
                .ToArray();
            var duplicateNames = groups.Where(group => group.Count() > 1)
                .Select(group => group.Key).OrderBy(name => name, StringComparer.Ordinal).ToArray();
            if (duplicateNames.Length > 0)
                throw new InvalidOperationException("LOD0 has ambiguous duplicate bone/transform names: " +
                    string.Join(", ", duplicateNames));
            return groups.ToDictionary(group => group.Key, group => group.Single(), StringComparer.Ordinal);
        }


        private static void ConvertMaterialsToUrp(GameObject root)
        {
            Shader urpLit = Shader.Find(UrpLitShaderName);
            if (urpLit == null)
                throw new InvalidOperationException("URP Lit shader is unavailable. Verify the URP package is resolved.");

            EnsureFolder(MaterialFolder);
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var sourceMaterials = renderer.sharedMaterials;
                if (sourceMaterials == null || sourceMaterials.Length == 0)
                    throw new InvalidOperationException("Cattle renderer has no source materials: " + renderer.name);

                var convertedMaterials = new Material[sourceMaterials.Length];
                for (int index = 0; index < sourceMaterials.Length; index++)
                {
                    var source = sourceMaterials[index];
                    if (source == null)
                        throw new InvalidOperationException("Cattle renderer has a missing source material: " + renderer.name);

                    string assetName = "LD_Cattle_" + SanitizeAssetName(renderer.gameObject.name) +
                        "_" + SanitizeAssetName(source.name) + "_" + index;
                    string assetPath = MaterialFolder + "/" + assetName + ".mat";
                    var target = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
                    if (target == null)
                    {
                        target = new Material(urpLit);
                        target.name = assetName;
                        AssetDatabase.CreateAsset(target, assetPath);
                    }
                    else
                    {
                        target.shader = urpLit;
                    }

                    CopySourceMaterialToUrp(source, target);
                    convertedMaterials[index] = target;
                }

                renderer.sharedMaterials = convertedMaterials;
            }
            AssetDatabase.SaveAssets();
        }

        private static void CopySourceMaterialToUrp(Material source, Material target)
        {
            string baseProperty = FindTextureProperty(source, "_BaseMap", "_MainTex");
            if (baseProperty == null)
                throw new InvalidOperationException("Source cattle material has no base-colour texture: " + source.name);

            CopyTextureProperty(source, target, baseProperty, "_BaseMap");
            target.SetColor("_BaseColor", GetColorProperty(source, Color.white, "_BaseColor", "_Color"));

            string normalProperty = FindTextureProperty(source, "_BumpMap", "_NormalMap");
            if (normalProperty != null)
            {
                CopyTextureProperty(source, target, normalProperty, "_BumpMap");
                target.EnableKeyword("_NORMALMAP");
            }
            else
            {
                target.SetTexture("_BumpMap", null);
                target.DisableKeyword("_NORMALMAP");
            }

            string metallicProperty = FindTextureProperty(source, "_MetallicGlossMap");
            if (metallicProperty != null)
            {
                CopyTextureProperty(source, target, metallicProperty, "_MetallicGlossMap");
                target.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            else
            {
                target.SetTexture("_MetallicGlossMap", null);
                target.DisableKeyword("_METALLICSPECGLOSSMAP");
            }

            string occlusionProperty = FindTextureProperty(source, "_OcclusionMap");
            if (occlusionProperty != null)
            {
                CopyTextureProperty(source, target, occlusionProperty, "_OcclusionMap");
                target.EnableKeyword("_OCCLUSIONMAP");
            }

            string emissionProperty = FindTextureProperty(source, "_EmissionMap");
            if (emissionProperty != null)
            {
                CopyTextureProperty(source, target, emissionProperty, "_EmissionMap");
                target.SetColor("_EmissionColor",
                    GetColorProperty(source, Color.white, "_EmissionColor"));
                target.EnableKeyword("_EMISSION");
            }

            target.SetFloat("_Metallic", GetFloatProperty(source, target.GetFloat("_Metallic"), "_Metallic"));
            target.SetFloat("_Smoothness", GetFloatProperty(source,
                GetFloatProperty(source, target.GetFloat("_Smoothness"), "_Glossiness"), "_Smoothness"));
            target.SetFloat("_BumpScale", GetFloatProperty(source, target.GetFloat("_BumpScale"), "_BumpScale"));
            target.SetFloat("_OcclusionStrength",
                GetFloatProperty(source, target.GetFloat("_OcclusionStrength"), "_OcclusionStrength"));
            EditorUtility.SetDirty(target);
        }

        private static void CopyTextureProperty(Material source, Material target,
            string sourceProperty, string targetProperty)
        {
            Texture texture = source.GetTexture(sourceProperty);
            target.SetTexture(targetProperty, texture);
            target.SetTextureScale(targetProperty, source.GetTextureScale(sourceProperty));
            target.SetTextureOffset(targetProperty, source.GetTextureOffset(sourceProperty));
        }

        private static string FindTextureProperty(Material material, params string[] candidates)
        {
            foreach (string candidate in candidates)
                if (material.HasProperty(candidate) && material.GetTexture(candidate) != null)
                    return candidate;
            return null;
        }

        private static Color GetColorProperty(Material material, Color fallback, params string[] candidates)
        {
            foreach (string candidate in candidates)
                if (material.HasProperty(candidate))
                    return material.GetColor(candidate);
            return fallback;
        }

        private static float GetFloatProperty(Material material, float fallback, params string[] candidates)
        {
            foreach (string candidate in candidates)
                if (material.HasProperty(candidate))
                    return material.GetFloat(candidate);
            return fallback;
        }

        private static string SanitizeAssetName(string value)
        {
            var characters = value.Select(character =>
                char.IsLetterOrDigit(character) || character == '_' || character == '-'
                    ? character : '_').ToArray();
            return new string(characters);
        }

        private static void ValidateSavedPrefab()
        {
            GameObject prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
            if (prefab == null)
                throw new InvalidOperationException("Unity could not reload the saved cattle prefab.");

            try
            {
                var pipeline = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
                if (pipeline == null || QualitySettings.renderPipeline != pipeline)
                    throw new InvalidOperationException("Cattle prefab validation requires the configured URP asset on the active quality level.");

                var lodGroup = prefab.GetComponent<LODGroup>();
                if (lodGroup == null)
                    throw new InvalidOperationException("Saved cattle prefab has no LODGroup.");
                var lods = lodGroup.GetLODs();
                if (lods.Length != 3 || !(lods[0].screenRelativeTransitionHeight >
                    lods[1].screenRelativeTransitionHeight &&
                    lods[1].screenRelativeTransitionHeight > lods[2].screenRelativeTransitionHeight))
                    throw new InvalidOperationException("Saved cattle prefab must contain three descending LOD levels.");

                var animators = prefab.GetComponentsInChildren<Animator>(true);
                if (animators.Length != 1 || animators[0].avatar == null ||
                    animators[0].runtimeAnimatorController == null)
                    throw new InvalidOperationException("Saved cattle prefab must have exactly one configured hero Animator.");

                var heroBones = new HashSet<Transform>(
                    animators[0].transform.root.GetComponentsInChildren<Transform>(true));
                foreach (var lod in lods)
                {
                    if (lod.renderers == null || lod.renderers.Length == 0)
                        throw new InvalidOperationException("Every cattle LOD must contain at least one renderer.");
                    foreach (var renderer in lod.renderers)
                    {
                        if (renderer == null || renderer.sharedMaterials == null ||
                            renderer.sharedMaterials.Length == 0 ||
                            renderer.sharedMaterials.Any(material => material == null))
                            throw new InvalidOperationException("Saved cattle LOD contains a missing renderer or material.");
                        foreach (var material in renderer.sharedMaterials)
                        {
                            if (material.shader == null || material.shader.name != UrpLitShaderName)
                                throw new InvalidOperationException("Cattle material is not using URP/Lit: " + material.name);
                            if (!material.HasProperty("_BaseMap") || material.GetTexture("_BaseMap") == null)
                                throw new InvalidOperationException("Cattle URP material lost its base-colour texture: " + material.name);
                        }
                        var skinned = renderer as SkinnedMeshRenderer;
                        if (skinned == null || skinned.sharedMesh == null || skinned.bones.Length == 0)
                            throw new InvalidOperationException("Every cattle LOD renderer must have a valid skinned mesh.");
                        if (skinned.bones.Any(bone => bone == null || !heroBones.Contains(bone)))
                            throw new InvalidOperationException("A cattle LOD references a bone outside the shared hero skeleton.");
                        if (skinned.rootBone != null && !heroBones.Contains(skinned.rootBone))
                            throw new InvalidOperationException("A cattle LOD root bone is outside the shared hero skeleton.");
                    }
                }

                bool heroHasNormalMap = lods[0].renderers
                    .SelectMany(renderer => renderer.sharedMaterials)
                    .Any(material => material.HasProperty("_BumpMap") && material.GetTexture("_BumpMap") != null);
                if (!heroHasNormalMap)
                    throw new InvalidOperationException("Cattle hero LOD0 lost its normal map during URP material conversion.");

                var controller = animators[0].runtimeAnimatorController as AnimatorController;
                if (controller == null)
                    throw new InvalidOperationException("Cattle Animator Controller is not an editable AnimatorController.");
                var states = controller.layers[0].stateMachine.states.Select(entry => entry.state.name)
                    .ToHashSet(StringComparer.Ordinal);
                foreach (string required in new[] { "Idle", "Graze", "Walk", "Trot" })
                    if (!states.Contains(required))
                        throw new InvalidOperationException("Cattle Animator Controller is missing state: " + required);

                if (prefab.GetComponent<CapsuleCollider>() == null)
                    throw new InvalidOperationException("Saved cattle prefab has no interaction collider.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        private static SkinnedMeshRenderer[] CreateLowerLod(GameObject asset, Transform root,
            string name, IReadOnlyDictionary<string, Transform> boneMap, string meshBuildFolder)
        {
            var instance = PrefabUtility.InstantiatePrefab(asset) as GameObject;
            if (instance == null) throw new InvalidOperationException("Could not instantiate " + name + ".");
            instance.name = name;
            instance.transform.SetParent(root, false);

            foreach (var animator in instance.GetComponentsInChildren<Animator>(true))
                UnityEngine.Object.DestroyImmediate(animator);

            var renderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length == 0)
                throw new InvalidOperationException(name + " contains no skinned mesh renderers.");
            int rendererIndex = 0;
            foreach (var renderer in renderers)
            {
                var rebound = new Transform[renderer.bones.Length];
                for (int index = 0; index < renderer.bones.Length; index++)
                {
                    string boneName = renderer.bones[index].name;
                    if (!boneMap.TryGetValue(boneName, out rebound[index]))
                        throw new InvalidOperationException(name + " has a bone missing from LOD0: " + boneName);
                }
                renderer.bones = rebound;
                if (renderer.rootBone != null)
                {
                    if (!boneMap.TryGetValue(renderer.rootBone.name, out var rootBone))
                        throw new InvalidOperationException(name + " root bone is missing from LOD0.");
                    renderer.rootBone = rootBone;
                }

                // Imported lower-LOD bind poses refer to their own source skeleton.
                // Recalculate them against the hero bones and this renderer's final
                // transform, then persist a separate mesh asset used by the prefab.
                var reboundMesh = UnityEngine.Object.Instantiate(renderer.sharedMesh);
                reboundMesh.name = "LD_Cattle_" + name + "_" + SanitizeAssetName(renderer.gameObject.name) +
                    "_" + rendererIndex;
                var bindposes = new Matrix4x4[rebound.Length];
                Matrix4x4 rendererToWorld = renderer.transform.localToWorldMatrix;
                for (int index = 0; index < rebound.Length; index++)
                    bindposes[index] = rebound[index].worldToLocalMatrix * rendererToWorld;
                reboundMesh.bindposes = bindposes;

                string meshPath = meshBuildFolder + "/" + reboundMesh.name + ".asset";
                AssetDatabase.CreateAsset(reboundMesh, meshPath);
                renderer.sharedMesh = reboundMesh;
                rendererIndex++;
            }
            return renderers;
        }

        private static void CleanupOldReboundMeshBuilds(string currentBuildFolder)
        {
            string[] folders = AssetDatabase.GetSubFolders(ReboundMeshFolder);
            foreach (string folder in folders)
                if (!string.Equals(folder, currentBuildFolder, StringComparison.Ordinal))
                    AssetDatabase.DeleteAsset(folder);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string folder = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif
