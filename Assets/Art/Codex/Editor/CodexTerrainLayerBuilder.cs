using UnityEditor;
using UnityEngine;

namespace AirRTS.Art.Editor
{
    public static class CodexTerrainLayerBuilder
    {
        private const string Root = "Assets/Art/Codex/Terrain/";

        public static void BuildTerrainLayers()
        {
            Build("grass", 8f);
            Build("forest_floor", 10f);
            Build("rock", 16f);
            Build("sand_mud", 12f);
            Build("snow", 18f);
            AssetDatabase.SaveAssets();
        }

        private static Texture2D Import(string path, bool normal)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer)
                throw new UnityException("Missing texture importer for " + path);

            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.convertToNormalmap = false;
            importer.flipGreenChannel = false;
            importer.sRGBTexture = !normal;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!texture)
                throw new UnityException("Texture import failed for " + path);
            return texture;
        }

        private static void Build(string id, float size)
        {
            string path = Root + id + ".terrainlayer";
            var diffuse = Import(Root + id + "_albedo.png", false);
            var normal = Import(Root + id + "_normal.png", true);
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (!layer)
            {
                layer = new TerrainLayer { name = id };
                AssetDatabase.CreateAsset(layer, path);
            }

            layer.diffuseTexture = diffuse;
            layer.normalMapTexture = normal;
            layer.tileSize = new Vector2(size, size);
            layer.normalScale = 1f;
            layer.smoothness = 0.03f;
            layer.metallic = 0f;
            EditorUtility.SetDirty(layer);
        }
    }
}
