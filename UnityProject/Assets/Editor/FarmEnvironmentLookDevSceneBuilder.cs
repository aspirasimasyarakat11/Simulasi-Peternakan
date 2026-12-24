#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace LivestockDynasty.UnityPrototype.Editor
{
    /// <summary>
    /// Builds a playable-scale, procedural farm environment look-development scene.
    /// Geometry is deliberately modular and replaceable by authored production assets.
    /// </summary>
    public static class FarmEnvironmentLookDevSceneBuilder
    {
        private const string CattlePrefabPath = "Assets/Resources/Animals/Cattle/LD_cattle_dairy_unassigned.prefab";
        private const string ScenePath = "Assets/Scenes/FarmEnvironmentLookDev.unity";
        private const string MaterialFolder = "Assets/Art/FarmEnvironment/Materials";
        private const string TextureFolder = "Assets/Art/FarmEnvironment/Textures";

        [MenuItem("Livestock Dynasty/Build Farm Environment Lookdev")]
        public static void Build()
        {
            var cattlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CattlePrefabPath);
            if (cattlePrefab == null)
                throw new InvalidOperationException("Build the cattle vertical-slice prefab before the farm environment scene.");

            EnsureFolder("Assets/Scenes");
            EnsureFolder("Assets/Art");
            EnsureFolder("Assets/Art/FarmEnvironment");
            EnsureFolder(MaterialFolder);
            EnsureFolder(TextureFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.48f, 0.60f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.34f, 0.39f, 0.31f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.14f, 0.10f);
            RenderSettings.reflectionIntensity = 0.8f;
            RenderSettings.skybox = null;

            Material grass = Mat("LD_Farm_Grass", new Color(0.20f, 0.31f, 0.16f), 0.0f, 0.0f);
            Material earth = Mat("LD_Farm_Earth", new Color(0.30f, 0.22f, 0.14f), 0.0f, 0.05f);
            Material concrete = Mat("LD_Farm_Concrete", new Color(0.39f, 0.40f, 0.37f), 0.0f, 0.12f);
            Material timber = Mat("LD_Farm_Timber", new Color(0.25f, 0.13f, 0.075f), 0.0f, 0.18f);
            Material barnWall = Mat("LD_Farm_BarnWall", new Color(0.58f, 0.34f, 0.22f), 0.0f, 0.12f);
            Material roof = Mat("LD_Farm_Roof", new Color(0.12f, 0.15f, 0.18f), 0.18f, 0.35f);
            Material metal = Mat("LD_Farm_GalvanizedMetal", new Color(0.42f, 0.48f, 0.50f), 0.72f, 0.58f);
            Material water = Mat("LD_Farm_Water", new Color(0.10f, 0.30f, 0.38f), 0.35f, 0.78f);
            Material leaf = Mat("LD_Farm_Foliage", new Color(0.12f, 0.25f, 0.10f), 0.0f, 0.0f);
            Material leafLight = Mat("LD_Farm_Foliage_Light", new Color(0.20f, 0.34f, 0.14f), 0.0f, 0.0f);
            Material trim = Mat("LD_Farm_Barn_Trim", new Color(0.78f, 0.69f, 0.52f), 0.0f, 0.12f);
            Material glass = Mat("LD_Farm_Window_Glass", new Color(0.16f, 0.28f, 0.32f), 0.45f, 0.82f);
            Material hay = Mat("LD_Farm_Hay", new Color(0.72f, 0.55f, 0.25f), 0.0f, 0.05f);

            ApplySurfaceTexture(grass, "LD_Tex_Grass", new Color(0.22f, 0.34f, 0.16f), 0.18f, 11, false, new Vector2(9, 9));
            ApplySurfaceTexture(earth, "LD_Tex_Earth", new Color(0.30f, 0.22f, 0.14f), 0.15f, 23, false, new Vector2(4, 4));
            ApplySurfaceTexture(concrete, "LD_Tex_Concrete", new Color(0.43f, 0.44f, 0.41f), 0.08f, 31, false, new Vector2(3, 3));
            ApplySurfaceTexture(timber, "LD_Tex_Timber", new Color(0.27f, 0.15f, 0.085f), 0.18f, 47, true, new Vector2(2, 3));
            ApplySurfaceTexture(barnWall, "LD_Tex_BarnWall", new Color(0.60f, 0.36f, 0.24f), 0.07f, 59, false, new Vector2(3, 3));
            ApplySurfaceTexture(roof, "LD_Tex_Roof", new Color(0.12f, 0.15f, 0.18f), 0.14f, 71, true, new Vector2(4, 4));
            ApplySurfaceTexture(metal, "LD_Tex_Galvanized", new Color(0.46f, 0.52f, 0.54f), 0.08f, 83, true, new Vector2(3, 3));
            ApplySurfaceTexture(hay, "LD_Tex_Hay", new Color(0.74f, 0.57f, 0.27f), 0.12f, 97, true, new Vector2(2, 2));

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Farm_Ground_40m";
            ground.transform.position = new Vector3(0, -0.08f, 0);
            ground.transform.localScale = new Vector3(4, 1, 4);
            ground.GetComponent<Renderer>().sharedMaterial = grass;

            BuildBarn(new Vector3(-7, 0, 4), barnWall, timber, roof, concrete, trim, metal, glass);
            BuildFarmProps(new Vector3(-7, 0, 4), timber, metal, hay, concrete);
            BuildSilo(new Vector3(-13, 0, 7), metal, roof);
            BuildPaddock(new Vector3(5, 0, 3), timber, metal, earth);
            BuildFeedAndWater(new Vector3(3, 0, 2), timber, metal, water);
            BuildTrees(leaf, leafLight, timber);
            BuildPath(earth, concrete);

            var cattle = PrefabUtility.InstantiatePrefab(cattlePrefab) as GameObject;
            if (cattle == null) throw new InvalidOperationException("Could not instantiate production cattle prefab.");
            cattle.name = "Farm_Cattle_Hero";
            cattle.transform.SetPositionAndRotation(new Vector3(5.5f, 0, 4.5f), Quaternion.Euler(0, 210, 0));

            CreateLight("Farm_Sun_Key", LightType.Directional, new Vector3(48, -32, 0),
                new Vector3(0, 7, 0), new Color(1f, 0.91f, 0.78f), 1.25f, 0f, true);
            CreateLight("Farm_Sky_Fill", LightType.Directional, new Vector3(18, 145, 0),
                Vector3.zero, new Color(0.68f, 0.78f, 1f), 0.32f, 0f, false);

            var cameraObject = new GameObject("Farm_LookDev_Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            cameraObject.transform.position = new Vector3(19, 13, 21);
            cameraObject.transform.LookAt(new Vector3(0, 1.0f, 2));
            camera.fieldOfView = 52;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 250;
            camera.allowHDR = true;
            camera.allowMSAA = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.48f, 0.62f, 0.75f);

            var probeObject = new GameObject("Farm_Reflection_Probe");
            probeObject.transform.position = new Vector3(0, 3, 0);
            var probe = probeObject.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.resolution = 128;
            probe.size = new Vector3(42, 18, 42);
            probe.intensity = 0.8f;

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save farm environment lookdev scene.");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Built farm environment lookdev scene: " + ScenePath);
        }

        public static void BuildForBatchMode()
        {
            try
            {
                Build();
                Debug.Log("LIVESTOCK_DYNASTY_FARM_ENVIRONMENT_LOOKDEV:PASS");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Debug.LogError("LIVESTOCK_DYNASTY_FARM_ENVIRONMENT_LOOKDEV:FAIL");
                EditorApplication.Exit(1);
            }
        }

        private static void BuildBarn(Vector3 p, Material wall, Material wood, Material roof, Material floor,
            Material trim, Material metal, Material glass)
        {
            Cube("Barn_Foundation", p + new Vector3(0, 0.12f, 0), new Vector3(12, 0.24f, 8), floor);
            Cube("Barn_Back_Wall", p + new Vector3(0, 2.0f, 3.8f), new Vector3(12, 4, 0.35f), wall);
            Cube("Barn_Left_Wall", p + new Vector3(-5.8f, 2.0f, 0), new Vector3(0.35f, 4, 7.5f), wall);
            Cube("Barn_Right_Wall", p + new Vector3(5.8f, 2.0f, 0), new Vector3(0.35f, 4, 7.5f), wall);
            for (int i = -2; i <= 2; i++)
                Cube("Barn_Post_" + i, p + new Vector3(i * 2.7f, 2.1f, -3.55f), new Vector3(0.22f, 4.2f, 0.22f), wood);
            Cube("Barn_Front_Beam", p + new Vector3(0, 4.05f, -3.55f), new Vector3(12, 0.28f, 0.3f), wood);
            var leftRoof = Cube("Barn_Roof_Left", p + new Vector3(-3, 4.65f, 0), new Vector3(6.6f, 0.22f, 8.5f), roof);
            leftRoof.transform.localRotation = Quaternion.Euler(0, 0, -24);
            var rightRoof = Cube("Barn_Roof_Right", p + new Vector3(3, 4.65f, 0), new Vector3(6.6f, 0.22f, 8.5f), roof);
            rightRoof.transform.localRotation = Quaternion.Euler(0, 0, 24);
            Cube("Barn_Ridge", p + new Vector3(0, 5.85f, 0), new Vector3(0.3f, 0.3f, 8.7f), wood);
            Cube("Barn_Feed_Aisle", p + new Vector3(0, 0.25f, -2.4f), new Vector3(2.2f, 0.12f, 5.0f), concrete);

            // Sliding double doors, framed openings, hardware and timber cladding.
            Cube("Barn_Door_Left", p + new Vector3(-1.85f, 1.62f, -3.30f), new Vector3(3.45f, 3.05f, 0.16f), wood);
            Cube("Barn_Door_Right", p + new Vector3(1.85f, 1.62f, -3.30f), new Vector3(3.45f, 3.05f, 0.16f), wood);
            for (int i = -2; i <= 2; i++)
            {
                Cube("Barn_Door_Batten_L", p + new Vector3(-1.85f + i * 0.58f, 1.62f, -3.19f),
                    new Vector3(0.075f, 2.88f, 0.045f), trim);
                Cube("Barn_Door_Batten_R", p + new Vector3(1.85f + i * 0.58f, 1.62f, -3.19f),
                    new Vector3(0.075f, 2.88f, 0.045f), trim);
            }
            Cube("Barn_Door_Header", p + new Vector3(0, 3.28f, -3.28f), new Vector3(7.6f, 0.22f, 0.28f), wood);
            Cube("Barn_Door_Track", p + new Vector3(0, 3.48f, -3.30f), new Vector3(7.9f, 0.09f, 0.12f), metal);
            for (int side = -1; side <= 1; side += 2)
            {
                Cube("Barn_Door_Handle", p + new Vector3(side * 0.22f, 1.55f, -3.08f),
                    new Vector3(0.08f, 0.42f, 0.08f), metal);
                Cube("Barn_Front_Trim", p + new Vector3(side * 5.82f, 2.0f, -3.48f),
                    new Vector3(0.16f, 4.0f, 0.18f), trim);
            }
            // Narrow high windows with contrasting frames on the visible side wall.
            BuildBarnWindow(p + new Vector3(-5.58f, 2.55f, -1.7f), wood, trim, glass);
            BuildBarnWindow(p + new Vector3(-5.58f, 2.55f, 1.3f), wood, trim, glass);
            // Raised roof seams and fascia make the roof read as corrugated farm metal.
            for (int i = 0; i < 10; i++)
            {
                float x = -5.75f + i * 0.58f;
                float y = 5.82f - Mathf.Abs(x) * 0.445f;
                float angle = x < 0 ? -24f : 24f;
                var rib = Cube("Barn_Roof_Rib", p + new Vector3(x, y, 0),
                    new Vector3(0.055f, 0.075f, 8.45f), metal);
                rib.transform.rotation = Quaternion.Euler(0, 0, angle);
            }
            Cube("Barn_Fascia_Front", p + new Vector3(0, 4.08f, -4.05f), new Vector3(12.2f, 0.18f, 0.16f), trim);
            Cube("Barn_Fascia_Back", p + new Vector3(0, 4.08f, 4.05f), new Vector3(12.2f, 0.18f, 0.16f), trim);
        }

        private static void BuildBarnWindow(Vector3 p, Material wood, Material trim, Material glass)
        {
            Cube("Barn_Window_Frame", p, new Vector3(0.18f, 1.05f, 1.35f), wood);
            Cube("Barn_Window_Glass", p + new Vector3(0.105f, 0, 0), new Vector3(0.045f, 0.82f, 1.10f), glass);
            Cube("Barn_Window_Mullion_V", p + new Vector3(0.14f, 0, 0), new Vector3(0.08f, 0.88f, 0.07f), trim);
            Cube("Barn_Window_Mullion_H", p + new Vector3(0.14f, 0, 0), new Vector3(0.08f, 0.07f, 1.16f), trim);
        }

        private static void BuildFarmProps(Vector3 p, Material wood, Material metal, Material hay, Material concrete)
        {
            // Stacked rectangular hay bales beside the service apron.
            for (int i = 0; i < 5; i++)
            {
                float x = -12.0f + (i % 3) * 1.05f;
                float z = -1.5f + (i / 3) * 0.9f;
                Cube("Hay_Bale", new Vector3(x, 0.48f + (i == 4 ? 0.92f : 0), z),
                    new Vector3(0.92f, 0.88f, 0.78f), hay);
            }
            // Utility crates, feed drums and a small service work area.
            Cube("Farm_Storage_Crate_A", p + new Vector3(6.9f, 0.48f, -2.0f), new Vector3(0.9f, 0.9f, 0.9f), wood);
            Cube("Farm_Storage_Crate_B", p + new Vector3(7.9f, 0.38f, -2.2f), new Vector3(0.72f, 0.72f, 0.72f), hay);
            for (int i = 0; i < 2; i++)
            {
                var drum = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                drum.name = "Farm_Feed_Drum";
                drum.transform.position = p + new Vector3(7.2f + i * 0.9f, 0.58f, 0.0f);
                drum.transform.localScale = new Vector3(0.62f, 0.58f, 0.62f);
                drum.GetComponent<Renderer>().sharedMaterial = metal;
            }
            Cube("Farm_Service_Pad", p + new Vector3(7.0f, 0.04f, -0.9f), new Vector3(4.2f, 0.08f, 3.4f), concrete);
        }

        private static void BuildSilo(Vector3 p, Material metal, Material cap)
        {
            var silo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            silo.name = "Feed_Silo";
            silo.transform.position = p + new Vector3(0, 3, 0);
            silo.transform.localScale = new Vector3(3.2f, 3, 3.2f);
            silo.GetComponent<Renderer>().sharedMaterial = metal;
            var lid = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lid.name = "Feed_Silo_Roof";
            lid.transform.position = p + new Vector3(0, 6.05f, 0);
            lid.transform.localScale = new Vector3(3.5f, 0.18f, 3.5f);
            lid.GetComponent<Renderer>().sharedMaterial = cap;
        }

        private static void BuildPaddock(Vector3 p, Material wood, Material metal, Material soil)
        {
            Cube("Paddock_Soil", p + new Vector3(0, 0.015f, 0), new Vector3(15, 0.08f, 12), soil);
            FenceSide(p, 15, true, wood, metal);
            FenceSide(p, 12, false, wood, metal);
            FenceSide(p + new Vector3(0, 0, 12), 15, true, wood, metal);
            FenceSide(p + new Vector3(15, 0, 0), 12, false, wood, metal);
        }

        private static void FenceSide(Vector3 p, float length, bool alongX, Material wood, Material metal)
        {
            int count = Mathf.CeilToInt(length / 2.5f);
            for (int i = 0; i <= count; i++)
            {
                float offset = Mathf.Min(length, i * 2.5f);
                Vector3 pos = p + (alongX ? new Vector3(offset, 0.85f, 0) : new Vector3(0, 0.85f, offset));
                Cube("Paddock_Post", pos, new Vector3(0.18f, 1.7f, 0.18f), wood);
            }
            for (int rail = 0; rail < 3; rail++)
            {
                Vector3 center = p + (alongX
                    ? new Vector3(length * 0.5f, 0.42f + rail * 0.42f, 0)
                    : new Vector3(0, 0.42f + rail * 0.42f, length * 0.5f));
                Vector3 size = alongX ? new Vector3(length, 0.10f, 0.12f) : new Vector3(0.12f, 0.10f, length);
                Cube("Paddock_Rail", center, size, rail == 2 ? metal : wood);
            }
        }

        private static void BuildFeedAndWater(Vector3 p, Material wood, Material metal, Material water)
        {
            Cube("Feed_Trough_Base", p + new Vector3(0, 0.42f, 0), new Vector3(2.4f, 0.5f, 0.8f), metal);
            Cube("Feed_Trough_Contents", p + new Vector3(0, 0.69f, 0), new Vector3(2.1f, 0.06f, 0.58f), wood);
            var trough = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trough.name = "Water_Trough";
            trough.transform.position = p + new Vector3(3.0f, 0.48f, 1.2f);
            trough.transform.localScale = new Vector3(2.0f, 0.65f, 1.0f);
            trough.GetComponent<Renderer>().sharedMaterial = metal;
            Cube("Water_Surface", p + new Vector3(3.0f, 0.82f, 1.2f), new Vector3(1.78f, 0.025f, 0.78f), water);
        }

        private static void BuildTrees(Material leaf, Material leafLight, Material wood)
        {
            Vector3[] positions = { new Vector3(-17, 0, -8), new Vector3(-19, 0, 4), new Vector3(17, 0, -10), new Vector3(18, 0, 12), new Vector3(-2, 0, 17) };
            for (int i = 0; i < positions.Length; i++)
            {
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.name = "Farm_Tree_Trunk";
                trunk.transform.position = positions[i] + new Vector3(0, 1.2f, 0);
                trunk.transform.localScale = new Vector3(0.42f, 1.2f, 0.42f);
                trunk.GetComponent<Renderer>().sharedMaterial = wood;
                var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown.name = "Farm_Tree_Canopy_Core";
                crown.transform.position = positions[i] + new Vector3(0, 3.0f, 0);
                crown.transform.localScale = new Vector3(2.35f, 2.65f, 2.35f);
                crown.GetComponent<Renderer>().sharedMaterial = leaf;
                for (int cluster = 0; cluster < 3; cluster++)
                {
                    float angle = cluster * 2.094f + i * 0.37f;
                    var foliage = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    foliage.name = "Farm_Tree_Foliage_Cluster";
                    foliage.transform.position = positions[i] + new Vector3(Mathf.Cos(angle) * 0.85f,
                        3.15f + (cluster % 2) * 0.48f, Mathf.Sin(angle) * 0.85f);
                    foliage.transform.localScale = new Vector3(1.55f, 1.75f, 1.55f);
                    foliage.GetComponent<Renderer>().sharedMaterial = cluster % 2 == 0 ? leaf : leafLight;
                }
            }
        }

        private static void BuildPath(Material earth, Material concrete)
        {
            Cube("Farm_Main_Dirt_Path", new Vector3(-1, 0.005f, -5), new Vector3(4.2f, 0.06f, 22), earth);
            Cube("Barn_Apron", new Vector3(-7, 0.015f, -0.4f), new Vector3(13, 0.08f, 3.5f), concrete);
        }

        private static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name = name;
            item.transform.position = position;
            item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = material;
            return item;
        }

        private static void ApplySurfaceTexture(Material material, string textureName, Color baseColor,
            float variation, int seed, bool grain, Vector2 tiling)
        {
            string path = TextureFolder + "/" + textureName + ".asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                const int size = 128;
                texture = new Texture2D(size, size, TextureFormat.RGBA32, true, false)
                {
                    name = textureName,
                    wrapMode = TextureWrapMode.Repeat,
                    filterMode = FilterMode.Trilinear,
                    anisoLevel = 4
                };
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    float v = y / (float)size;
                    for (int x = 0; x < size; x++)
                    {
                        float u = x / (float)size;
                        // Integer-frequency waves make the generated tile seamless at its edges.
                        float axis = grain ? v : u;
                        float cross = grain ? u : v;
                        float broad = Mathf.Sin((axis * 5f + seed * 0.013f) * Mathf.PI * 2f);
                        float fine = Mathf.Cos((axis * 17f + seed * 0.021f) * Mathf.PI * 2f);
                        float weave = Mathf.Sin((cross * 7f + seed * 0.017f) * Mathf.PI * 2f);
                        float noise = broad * 0.19f + fine * (grain ? 0.055f : 0.025f) +
                            weave * 0.045f + broad * weave * 0.07f;
                        float value = Mathf.Clamp01(0.5f + noise);
                        Color tint = Color.Lerp(baseColor * (1f - variation), baseColor * (1f + variation), value);
                        tint.a = 1f;
                        pixels[y * size + x] = tint;
                    }
                }
                texture.SetPixels(pixels);
                texture.Apply(true, false);
                AssetDatabase.CreateAsset(texture, path);
            }

            material.mainTexture = texture;
            material.mainTextureScale = tiling;
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            EditorUtility.SetDirty(material);
        }

        private static Material Mat(string name, Color color, float metallic, float smoothness)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) throw new InvalidOperationException("No supported Lit shader is available.");
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetColor("_BaseColor", color);
            material.SetColor("_Color", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void CreateLight(string name, LightType type, Vector3 rotation, Vector3 position,
            Color color, float intensity, float range, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(rotation);
            var light = go.AddComponent<Light>();
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string folder = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif
