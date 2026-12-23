#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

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

        [MenuItem("Livestock Dynasty/Build Cattle Vertical Slice Prefab")]
        public static void Build()
        {
            var lod0Asset = LoadModel(Lod0Path, true);
            var lod1Asset = LoadModel(Lod1Path, false);
            var lod2Asset = LoadModel(Lod2Path, false);
            ValidateHeroAnimations(Lod0Path);

            GameObject root = new GameObject("LD_cattle_dairy_unassigned");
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

                var lod1 = CreateLowerLod(lod1Asset, root.transform, "LOD1", boneMap);
                var lod2 = CreateLowerLod(lod2Asset, root.transform, "LOD2", boneMap);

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

                var bounds = group.GetLODs().SelectMany(lod => lod.renderers)
                    .Where(renderer => renderer != null)
                    .Select(renderer => renderer.bounds)
                    .Aggregate((left, right) => { left.Encapsulate(right); return left; });
                var collider = root.AddComponent<CapsuleCollider>();
                collider.direction = 1;
                collider.center = root.transform.InverseTransformPoint(bounds.center);
                collider.height = Mathf.Max(0.1f, bounds.size.y);
                collider.radius = Mathf.Max(0.1f, Mathf.Max(bounds.size.x, bounds.size.z) * 0.28f);

                EnsureFolder("Assets/Resources/Animals/Cattle");
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("Built cattle vertical-slice prefab: " + PrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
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
                importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel;
            if (changed)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.importAnimation = importAnimations;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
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
            var bones = root.GetComponentsInChildren<Transform>(true)
                .GroupBy(transform => transform.name, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
            return bones;
        }

        private static SkinnedMeshRenderer[] CreateLowerLod(GameObject asset, Transform root,
            string name, IReadOnlyDictionary<string, Transform> boneMap)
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
            }
            return renderers;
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
