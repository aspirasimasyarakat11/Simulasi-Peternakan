#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LivestockDynasty.UnityPrototype.Editor
{
    /// <summary>
    /// Produces an evidence-based coverage report for the seven playable species.
    /// Presence checks do not replace manual anatomy, animation or visual review.
    /// </summary>
    public static class SevenSpeciesVisualCoverageAudit
    {
        private static readonly string[] Species =
        {
            "cattle", "chicken", "goat", "sheep", "pig", "duck", "horse"
        };

        [MenuItem("Livestock Dynasty/Generate Seven-Species Visual Coverage Report")]
        public static void GenerateReport()
        {
            var modelPaths = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Art" })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            var prefabPaths = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/Animals" })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();

            var report = new StringBuilder();
            report.AppendLine("# Seven-Species Visual Asset Coverage");
            report.AppendLine();
            report.AppendLine("Generated: " + DateTime.UtcNow.ToString("O"));
            report.AppendLine();
            report.AppendLine("> Automated presence checks only. A passing prefab still requires manual anatomy, topology, material, deformation, animation and in-scene visual review.");
            report.AppendLine();
            report.AppendLine("| Species | Source models | Prefabs | Technical prefab passes | Status |");
            report.AppendLine("|---|---:|---:|---:|---|");

            foreach (string species in Species)
            {
                string artFolder = "Assets/Art/" + species + "/";
                string prefabFolder = "Assets/Resources/Animals/" + ToFolderName(species) + "/";
                var speciesModels = modelPaths.Where(path =>
                    path.StartsWith(artFolder, StringComparison.OrdinalIgnoreCase)).ToArray();
                var speciesPrefabs = prefabPaths.Where(path =>
                    path.StartsWith(prefabFolder, StringComparison.OrdinalIgnoreCase)).ToArray();
                int qualified = speciesPrefabs.Count(IsTechnicallyQualifiedPrefab);
                string status = qualified > 0 ? "Prefab technical gate present" :
                    speciesModels.Length > 0 ? "Source model only — prefab gate open" :
                    "No production model asset — placeholder coverage only";
                report.AppendLine("| " + species + " | " + speciesModels.Length + " | " +
                    speciesPrefabs.Length + " | " + qualified + " | " + status + " |");
            }

            report.AppendLine();
            report.AppendLine("## Technical prefab gate");
            report.AppendLine();
            report.AppendLine("A prefab is counted only when it contains an LODGroup, at least one SkinnedMeshRenderer with assigned materials, and exactly one configured Animator with an Avatar and RuntimeAnimatorController.");
            report.AppendLine();
            report.AppendLine("This report does not claim species completion and does not validate mesh anatomy, rig correctness, clip quality, biological phenotype accuracy, draw-call performance, or Play Mode behavior.");

            string directory = Path.Combine(Application.dataPath, "Reports");
            Directory.CreateDirectory(directory);
            string outputPath = Path.Combine(directory, "SevenSpeciesVisualCoverage.md");
            File.WriteAllText(outputPath, report.ToString());
            AssetDatabase.Refresh();
            Debug.Log("Seven-species visual coverage report written to " + outputPath);
        }

        private static string ToFolderName(string species)
        {
            return species == "cattle" ? "Cattle" :
                char.ToUpperInvariant(species[0]) + species.Substring(1);
        }

        private static bool IsTechnicallyQualifiedPrefab(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null || prefab.GetComponent<LODGroup>() == null)
                return false;

            var skinnedRenderers = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (skinnedRenderers.Length == 0 || skinnedRenderers.Any(renderer =>
                renderer.sharedMesh == null || renderer.sharedMaterials.Length == 0 ||
                renderer.sharedMaterials.Any(material => material == null)))
                return false;

            var animators = prefab.GetComponentsInChildren<Animator>(true);
            return animators.Length == 1 && animators[0].avatar != null &&
                animators[0].runtimeAnimatorController != null;
        }
    }
}
#endif
