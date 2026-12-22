using System.IO;
using LivestockDynasty.UnityPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LivestockDynasty.UnityEditor
{
    public static class LivestockDynastySceneBuilder
    {
        [MenuItem("Livestock Dynasty/Create Prototype Scene")]
        public static void CreatePrototypeScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("Livestock Dynasty Prototype Farm");
            root.AddComponent<LivestockDynastyPrototypeBootstrap>();

            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 58;
            cameraObject.transform.position = new Vector3(0, 18, -27);
            cameraObject.transform.rotation = Quaternion.Euler(28, 0, 0);
            cameraObject.AddComponent<PrototypeCameraController>();

            var lightObject = new GameObject("Farm Sun");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightObject.transform.rotation = Quaternion.Euler(48, -32, 0);

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/FarmPrototype.unity");
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/FarmPrototype.unity", true)
            };
            Selection.activeGameObject = root;
            EditorUtility.DisplayDialog("Livestock Dynasty",
                "Prototype scene created. Open Assets/Scenes/FarmPrototype.unity and press Play.",
                "OK");
        }
    }
}