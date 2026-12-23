#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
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

        private static void ValidateGeneratedAssets()
        {
            var pipeline = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null || QualitySettings.renderPipeline != pipeline)
                throw new InvalidOperationException("URP is not active for the default and current quality settings.");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
                throw new InvalidOperationException("The generated cattle prefab is missing.");

            var lodGroup = prefab.GetComponent<LODGroup>();
            if (lodGroup == null)
                throw new InvalidOperationException("The generated cattle prefab has no LODGroup.");

            var lods = lodGroup.GetLODs();
            if (lods.Length != 3)
                throw new InvalidOperationException("The cattle prefab must contain exactly three LOD levels.");

            foreach (var lod in lods)
            {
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

            AssetDatabase.SaveAssets();
        }
    }
}
#endif
