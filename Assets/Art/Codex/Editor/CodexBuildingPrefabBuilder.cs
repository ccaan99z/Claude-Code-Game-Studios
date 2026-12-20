using UnityEngine;
using UnityEditor;

namespace AirRTS.Art.Editor
{
    public static class CodexBuildingPrefabBuilder
    {
        const string Folder = "Assets/Art/Codex/Buildings/";
        static readonly string[] Parts = {
            "Graphite", "Armor", "Steel", "Glass", "Lamp", "Amber", "TeamColor", "Antenna"
        };

        [MenuItem("Tools/AirRTS/Build Codex Building Prefabs")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Folder.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".obj")) continue;
                string id = path.Substring(Folder.Length, path.Length - Folder.Length - 4);
                if (id != id.ToLowerInvariant()) continue;

                var root = new GameObject(id);
                try
                {
                    foreach (string part in Parts)
                    {
                        string source = part == "Graphite" ? path : Folder + id + "_" + part + ".obj";
                        var importer = AssetImporter.GetAtPath(source) as ModelImporter;
                        if (!importer)
                        {
                            if (part == "Graphite" || part == "TeamColor" ||
                                (part == "Antenna" && id == "radar_station"))
                                throw new UnityException("Missing model " + source);
                            continue;
                        }
                        if (importer.globalScale != 1f || importer.useFileScale ||
                            importer.importNormals != ModelImporterNormals.Calculate ||
                            importer.normalSmoothingAngle != 0f ||
                            importer.materialImportMode != ModelImporterMaterialImportMode.None)
                        {
                            importer.globalScale = 1f;
                            importer.useFileScale = false;
                            importer.importNormals = ModelImporterNormals.Calculate;
                            importer.normalSmoothingAngle = 0f;
                            importer.materialImportMode = ModelImporterMaterialImportMode.None;
                            importer.SaveAndReimport();
                        }
                        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(source);
                        string color = part == "Antenna" ? "Steel" : part;
                        var material = AssetDatabase.LoadAssetAtPath<Material>(
                            "Assets/Art/Codex/Units/" + color + ".mat");
                        if (!mesh || !material) throw new UnityException("Missing mesh or material for " + source);

                        // All parts share the ground origin, directly below the radar spindle.
                        var child = new GameObject(part);
                        child.transform.SetParent(root.transform, false);
                        child.AddComponent<MeshFilter>().sharedMesh = mesh;
                        child.AddComponent<MeshRenderer>().sharedMaterial = material;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, Folder + id + ".prefab", out bool saved);
                    if (!saved) throw new UnityException("Failed to save " + id);
                }
                finally
                {
                    Object.DestroyImmediate(root);
                }
            }
        }
    }
}
