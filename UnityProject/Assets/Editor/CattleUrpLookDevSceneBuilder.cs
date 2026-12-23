#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace LivestockDynasty.UnityPrototype.Editor
{
    /// <summary>
    /// Creates a neutral URP look-development scene for inspecting the imported
    /// cattle prefab, PBR material transfer, shadows, and close-up presentation.
    /// This is an asset-review scene, not the final gameplay farm environment.
    /// </summary>
    public static class CattleUrpLookDevSceneBuilder
    {
        private const string PrefabPath = "Assets/Resources/Animals/Cattle/LD_cattle_dairy_unassigned.prefab";
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = "Assets/Scenes/CattleURPLookDev.unity";
        private const string GroundMaterialPath = "Assets/Art/Cattle/Materials/LD_Cattle_LookDev_Ground.mat";

        [MenuItem("Livestock Dynasty/Build Cattle URP Lookdev Scene")]
        public static void Build()
        {
            CattleVerticalSlicePrefabBuilder.SetupUrpRendering();

            var cattlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (cattlePrefab == null)
                throw new InvalidOperationException(
                    "Cattle prefab is missing. Build the Cattle Vertical Slice Prefab first.");

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null)
                throw new InvalidOperationException("URP/Lit shader is unavailable.");

            EnsureFolder(SceneFolder);
            EnsureFolder("Assets/Art/Cattle/Materials");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(scene);
            ConfigureAmbientLighting();

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "LD_LookDev_Ground";
            ground.transform.position = new Vector3(0f, -0.025f, 0f);
            ground.transform.localScale = new Vector3(3f, 1f, 3f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = CreateGroundMaterial(litShader);

            var cattle = PrefabUtility.InstantiatePrefab(cattlePrefab) as GameObject;
            if (cattle == null)
                throw new InvalidOperationException("Unity could not instantiate the cattle prefab.");
            cattle.name = "Cattle_LookDev_Hero";
            cattle.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            CreateDirectionalLight("LD_LookDev_Key", new Vector3(42f, -32f, 0f),
                new Color(1f, 0.96f, 0.90f), 1.15f, 0.9f);
            CreatePointLight("LD_LookDev_Fill", new Vector3(-3.5f, 3.0f, 2.5f),
                new Color(0.78f, 0.86f, 1f), 260f, 10f);
            CreatePointLight("LD_LookDev_Rim", new Vector3(0.5f, 4.0f, -4.0f),
                new Color(1f, 0.92f, 0.82f), 360f, 9f);

            var probeObject = new GameObject("LD_LookDev_ReflectionProbe");
            probeObject.transform.position = new Vector3(0f, 1.5f, 0f);
            var probe = probeObject.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.resolution = 128;
            probe.size = new Vector3(28f, 12f, 28f);
            probe.center = new Vector3(0f, 0.5f, 0f);
            probe.intensity = 0.75f;
            probe.hdr = true;

            var cameraObject = new GameObject("LD_LookDev_Camera");
            var camera = cameraObject.AddComponent<Camera>();
            cameraObject.transform.position = new Vector3(4.8f, 2.9f, 4.6f);
            cameraObject.transform.LookAt(new Vector3(0f, 1.2f, 0f));
            camera.fieldOfView = 42f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 200f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.055f, 0.068f, 0.085f, 1f);
            camera.allowHDR = true;
            camera.allowMSAA = true;
            camera.useOcclusionCulling = true;
            camera.tag = "MainCamera";

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Unity could not save the cattle URP lookdev scene.");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Built cattle URP lookdev scene: " + ScenePath);
        }

        public static void BuildForBatchMode()
        {
            try
            {
                Build();
                Debug.Log("LIVESTOCK_DYNASTY_CATTLE_LOOKDEV_VALIDATION:PASS");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Debug.LogError("LIVESTOCK_DYNASTY_CATTLE_LOOKDEV_VALIDATION:FAIL");
                EditorApplication.Exit(1);
            }
        }

        private static void ConfigureAmbientLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.34f, 0.39f, 0.48f);
            RenderSettings.ambientEquatorColor = new Color(0.22f, 0.24f, 0.26f);
            RenderSettings.ambientGroundColor = new Color(0.075f, 0.08f, 0.07f);
            RenderSettings.reflectionIntensity = 0.75f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.skybox = null;
        }

        private static Material CreateGroundMaterial(Shader shader)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(GroundMaterialPath);
            if (material == null)
            {
                material = new Material(shader);
                material.name = "LD_Cattle_LookDev_Ground";
                AssetDatabase.CreateAsset(material, GroundMaterialPath);
            }
            else
            {
                material.shader = shader;
            }

            material.SetColor("_BaseColor", new Color(0.12f, 0.14f, 0.16f, 1f));
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.12f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void CreateDirectionalLight(string name, Vector3 euler,
            Color color, float intensity, float shadowStrength)
        {
            var lightObject = new GameObject(name);
            lightObject.transform.rotation = Quaternion.Euler(euler);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = shadowStrength;
            light.shadowResolution = UnityEngine.Rendering.LightShadowResolution.High;
        }

        private static void CreatePointLight(string name, Vector3 position,
            Color color, float intensity, float range)
        {
            var lightObject = new GameObject(name);
            lightObject.transform.position = position;
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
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
