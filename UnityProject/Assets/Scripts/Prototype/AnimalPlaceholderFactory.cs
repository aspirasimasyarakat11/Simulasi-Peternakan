using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    /// <summary>
    /// Temporary low-poly blockout animals. Replace these primitives with rigged,
    /// species- and breed-accurate models before a production art milestone.
    /// </summary>
    public static class AnimalPlaceholderFactory
    {
        private static int _nextPrototypeSequence;

        public static GameObject Create(string species, Vector3 position, string prototypeId = null,
            bool needsAttention = false, string persistentAnimalId = null,
            bool birthTimeKnown = false, AnimalSex? initialSex = null)
        {
            if (string.IsNullOrWhiteSpace(species))
                throw new System.ArgumentException("Species is required.", nameof(species));

            // Use the production dairy-cattle visual only when the domain explicitly identifies a female.
            // Unknown-sex and male animals keep the neutral blockout; the source is breed-unassigned.
            if (species == "cattle" && initialSex == AnimalSex.Female)
            {
                var productionCattle = Resources.Load<GameObject>(
                    "Animals/Cattle/LD_cattle_dairy_unassigned");
                if (productionCattle != null)
                {
                    var productionRoot = Object.Instantiate(productionCattle, position, Quaternion.identity);
                    productionRoot.name = "Cattle production visual — breed unassigned";
                    var productionActor = productionRoot.GetComponent<PrototypeAnimalActor>();
                    if (productionActor == null)
                        productionActor = productionRoot.AddComponent<PrototypeAnimalActor>();
                    productionActor.Initialize(species,
                        string.IsNullOrWhiteSpace(prototypeId) ? CreatePrototypeId(species) : prototypeId,
                        needsAttention, AnimalSex.Female, birthTimeKnown);
                    if (!string.IsNullOrWhiteSpace(persistentAnimalId))
                        productionActor.SetPersistentAnimalId(persistentAnimalId, birthTimeKnown);
                    return productionRoot;
                }
            }

            var root = new GameObject(species + " visual blockout");
            root.transform.position = position;
            var actor = root.AddComponent<PrototypeAnimalActor>();
            actor.Initialize(species, string.IsNullOrWhiteSpace(prototypeId) ? CreatePrototypeId(species) : prototypeId,
                needsAttention, initialSex, birthTimeKnown);
            if (!string.IsNullOrWhiteSpace(persistentAnimalId))
                actor.SetPersistentAnimalId(persistentAnimalId, birthTimeKnown);
            Color coat = CoatFor(species);

            Part(root.transform, PrimitiveType.Sphere, "Body", new Vector3(0, 0.95f, 0),
                BodyScale(species), coat);
            Part(root.transform, PrimitiveType.Sphere, "Head", HeadPosition(species),
                HeadScale(species), coat);

            if (species == "cattle")
            {
                Part(root.transform, PrimitiveType.Sphere, "Left black patch",
                    new Vector3(-0.34f, 1.05f, -0.02f), new Vector3(0.18f, 0.32f, 0.25f), Color.black);
                Part(root.transform, PrimitiveType.Sphere, "Right black patch",
                    new Vector3(0.32f, 1.02f, 0.05f), new Vector3(0.17f, 0.27f, 0.22f), Color.black);
                Part(root.transform, PrimitiveType.Capsule, "Left horn",
                    new Vector3(-0.18f, 1.72f, 0.48f), new Vector3(0.06f, 0.25f, 0.06f), new Color(0.9f, 0.82f, 0.63f));
                Part(root.transform, PrimitiveType.Capsule, "Right horn",
                    new Vector3(0.18f, 1.72f, 0.48f), new Vector3(0.06f, 0.25f, 0.06f), new Color(0.9f, 0.82f, 0.63f));
                Part(root.transform, PrimitiveType.Sphere, "Udder",
                    new Vector3(0, 0.57f, -0.1f), new Vector3(0.28f, 0.18f, 0.3f), new Color(0.92f, 0.58f, 0.62f));
            }
            else if (species == "chicken")
            {
                Part(root.transform, PrimitiveType.Cube, "Beak",
                    new Vector3(0, 1.24f, 0.56f), new Vector3(0.16f, 0.1f, 0.22f), new Color(1f, 0.55f, 0.05f));
                Part(root.transform, PrimitiveType.Sphere, "Comb",
                    new Vector3(0, 1.53f, 0.25f),
                    initialSex == AnimalSex.Male ? new Vector3(0.22f, 0.3f, 0.12f) : new Vector3(0.16f, 0.22f, 0.1f),
                    new Color(0.8f, 0.08f, 0.08f));
                if (initialSex == AnimalSex.Male)
                {
                    Part(root.transform, PrimitiveType.Capsule, "Rooster tail feather left",
                        new Vector3(-0.18f, 1.25f, -0.48f), new Vector3(0.08f, 0.38f, 0.08f), new Color(0.16f, 0.12f, 0.08f));
                    Part(root.transform, PrimitiveType.Capsule, "Rooster tail feather center",
                        new Vector3(0, 1.34f, -0.5f), new Vector3(0.08f, 0.46f, 0.08f), new Color(0.12f, 0.16f, 0.1f));
                    Part(root.transform, PrimitiveType.Capsule, "Rooster tail feather right",
                        new Vector3(0.18f, 1.25f, -0.48f), new Vector3(0.08f, 0.38f, 0.08f), new Color(0.16f, 0.12f, 0.08f));
                }
                Part(root.transform, PrimitiveType.Sphere, "Left wing",
                    new Vector3(-0.3f, 0.98f, 0), new Vector3(0.22f, 0.3f, 0.22f), coat * 0.85f);
                Part(root.transform, PrimitiveType.Sphere, "Right wing",
                    new Vector3(0.3f, 0.98f, 0), new Vector3(0.22f, 0.3f, 0.22f), coat * 0.85f);
            }
            else if (species == "goat")
            {
                Part(root.transform, PrimitiveType.Capsule, "Left horn",
                    new Vector3(-0.15f, 1.55f, 0.38f), new Vector3(0.045f, 0.28f, 0.045f), new Color(0.28f, 0.2f, 0.13f));
                Part(root.transform, PrimitiveType.Capsule, "Right horn",
                    new Vector3(0.15f, 1.55f, 0.38f), new Vector3(0.045f, 0.28f, 0.045f), new Color(0.28f, 0.2f, 0.13f));
                Part(root.transform, PrimitiveType.Capsule, "Beard",
                    new Vector3(0, 0.95f, 0.52f), new Vector3(0.12f, 0.22f, 0.12f), coat * 0.7f);
            }
            else if (species == "sheep")
            {
                for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                    Part(root.transform, PrimitiveType.Sphere, "Wool tuft",
                        new Vector3(x * 0.23f, 1.16f + (z == 0 ? 0.08f : 0), z * 0.2f),
                        new Vector3(0.34f, 0.32f, 0.32f), new Color(0.94f, 0.92f, 0.84f));
            }
            else if (species == "pig")
            {
                Part(root.transform, PrimitiveType.Cylinder, "Snout",
                    new Vector3(0, 0.92f, 0.63f), new Vector3(0.19f, 0.08f, 0.19f), new Color(0.94f, 0.53f, 0.62f));
                Part(root.transform, PrimitiveType.Cube, "Left ear",
                    new Vector3(-0.18f, 1.37f, 0.27f), new Vector3(0.12f, 0.22f, 0.08f), coat * 0.9f);
                Part(root.transform, PrimitiveType.Cube, "Right ear",
                    new Vector3(0.18f, 1.37f, 0.27f), new Vector3(0.12f, 0.22f, 0.08f), coat * 0.9f);
            }
            else if (species == "duck")
            {
                if (initialSex == AnimalSex.Male)
                    Part(root.transform, PrimitiveType.Sphere, "Drake green head marking",
                        new Vector3(0, 1.25f, 0.36f), new Vector3(0.23f, 0.22f, 0.22f), new Color(0.08f, 0.32f, 0.2f));
                Part(root.transform, PrimitiveType.Cube, "Bill",
                    new Vector3(0, 1.2f, 0.53f), new Vector3(0.24f, 0.08f, 0.23f), new Color(1f, 0.52f, 0.03f));
                Part(root.transform, PrimitiveType.Sphere, "Left wing",
                    new Vector3(-0.26f, 0.94f, 0), new Vector3(0.2f, 0.28f, 0.22f), coat * 0.9f);
                Part(root.transform, PrimitiveType.Sphere, "Right wing",
                    new Vector3(0.26f, 0.94f, 0), new Vector3(0.2f, 0.28f, 0.22f), coat * 0.9f);
            }
            else if (species == "horse")
            {
                Part(root.transform, PrimitiveType.Cube, "Neck",
                    new Vector3(0, 1.25f, 0.37f), new Vector3(0.28f, 0.75f, 0.32f), coat);
                Part(root.transform, PrimitiveType.Capsule, "Mane",
                    new Vector3(0, 1.62f, 0.28f), new Vector3(0.08f, 0.5f, 0.1f), new Color(0.12f, 0.08f, 0.06f));
                Part(root.transform, PrimitiveType.Capsule, "Tail",
                    new Vector3(0, 1.02f, -0.7f), new Vector3(0.07f, 0.42f, 0.07f), new Color(0.12f, 0.08f, 0.06f));
            }

            int legs = species == "chicken" || species == "duck" ? 2 : 4;
            for (int i = 0; i < legs; i++)
            {
                float x = legs == 2 ? (i == 0 ? -0.12f : 0.12f) : (i < 2 ? -0.24f : 0.24f);
                float z = legs == 2 ? 0 : (i % 2 == 0 ? -0.35f : 0.35f);
                float height = species == "horse" ? 0.72f :
                    (species == "chicken" || species == "duck" ? 0.35f : 0.52f);
                Part(root.transform, PrimitiveType.Capsule, "Leg " + i,
                    new Vector3(x, height * 0.5f, z), new Vector3(0.09f, height * 0.5f, 0.09f),
                    new Color(0.24f, 0.19f, 0.15f));
            }

            var label = new GameObject("Species label");
            label.transform.SetParent(root.transform, false);
            label.transform.localPosition = new Vector3(0, 2.05f, 0);
            var text = label.AddComponent<TextMesh>();
            text.text = species.ToUpperInvariant();
            text.fontSize = 40;
            text.characterSize = 0.08f;
            text.anchor = TextAnchor.MiddleCenter;
            text.color = Color.white;
            return root;
        }

        private static string CreatePrototypeId(string species)
        {
            _nextPrototypeSequence++;
            return "LD-" + species.ToUpperInvariant() + "-P" + _nextPrototypeSequence.ToString("D5");
        }

        private static Vector3 BodyScale(string species)
        {
            switch (species)
            {
                case "horse": return new Vector3(0.85f, 0.72f, 1.55f);
                case "pig": return new Vector3(0.9f, 0.72f, 1.2f);
                case "sheep": return new Vector3(0.88f, 0.8f, 1.1f);
                case "chicken": return new Vector3(0.42f, 0.55f, 0.62f);
                case "duck": return new Vector3(0.5f, 0.55f, 0.7f);
                case "goat": return new Vector3(0.68f, 0.72f, 1.0f);
                default: return new Vector3(0.95f, 0.85f, 1.4f);
            }
        }

        private static Vector3 HeadPosition(string species)
        {
            return species == "horse" ? new Vector3(0, 1.65f, 0.58f) :
                species == "chicken" || species == "duck" ? new Vector3(0, 1.2f, 0.42f) :
                new Vector3(0, 1.18f, 0.58f);
        }

        private static Vector3 HeadScale(string species)
        {
            return species == "horse" ? new Vector3(0.32f, 0.42f, 0.42f) :
                species == "chicken" || species == "duck" ? new Vector3(0.28f, 0.28f, 0.28f) :
                new Vector3(0.42f, 0.4f, 0.42f);
        }

        private static Color CoatFor(string species)
        {
            switch (species)
            {
                case "cattle": return new Color(0.93f, 0.91f, 0.85f);
                case "chicken": return new Color(0.86f, 0.62f, 0.22f);
                case "goat": return new Color(0.63f, 0.48f, 0.31f);
                case "sheep": return new Color(0.9f, 0.88f, 0.8f);
                case "pig": return new Color(0.88f, 0.56f, 0.62f);
                case "duck": return new Color(0.94f, 0.79f, 0.3f);
                case "horse": return new Color(0.42f, 0.22f, 0.12f);
                default: return Color.gray;
            }
        }

        private static GameObject Part(Transform parent, PrimitiveType type, string name,
            Vector3 localPosition, Vector3 localScale, Color color)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = SharedAnimalMaterial();
            var properties = SharedAnimalPropertyBlock();
            properties.Clear();
            properties.SetColor("_BaseColor", color);
            properties.SetColor("_Color", color);
            renderer.SetPropertyBlock(properties);
            return part;
        }

        private static MaterialPropertyBlock _sharedAnimalPropertyBlock;

        private static MaterialPropertyBlock SharedAnimalPropertyBlock()
        {
            if (_sharedAnimalPropertyBlock == null)
                _sharedAnimalPropertyBlock = new MaterialPropertyBlock();
            return _sharedAnimalPropertyBlock;
        }

        private static Material _sharedAnimalMaterial;

        private static Material SharedAnimalMaterial()
        {
            if (_sharedAnimalMaterial != null)
                return _sharedAnimalMaterial;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ??
                         Shader.Find("Standard") ?? Shader.Find("Hidden/InternalErrorShader");
            if (shader == null)
                throw new System.InvalidOperationException("No supported shader is available for prototype animal visuals.");

            _sharedAnimalMaterial = new Material(shader)
            {
                name = "LD_Shared_Prototype_Animal_Material"
            };
            return _sharedAnimalMaterial;
        }
    }
}