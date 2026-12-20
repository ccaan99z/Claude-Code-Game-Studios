using UnityEditor;
using UnityEngine;

namespace AirRTS.Art.Editor
{
    public static class CodexIconImporter
    {
        private const string Root = "Assets/Art/Codex/UI/Icons/";

        [MenuItem("Tools/AirRTS/Build Icons")]
        public static void BuildIcons()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var folders = new[] { Root + "Cards", Root + "Nato" };
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", folders))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png")) continue;

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
                count++;
            }
            Debug.Log($"AirRTS imported {count} icons.");
        }
    }
}
