using UnityEditor;
using UnityEngine;

namespace AirRTS.Art.Editor
{
    public static class CodexHudImporter
    {
        private const string Folder = "Assets/Art/Codex/UI/HUD/";

        [MenuItem("Tools/AirRTS/Build HUD")]
        public static void BuildHud()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Import("panel_main", 26, 14);
            Import("panel_small", 22, 10);
            Import("panel_tooltip", 20, 8);
            Import("button_normal", 10, 8);
            Import("button_hover", 10, 8);
            Import("button_pressed", 10, 8);
            Import("button_disabled", 10, 8);
            Import("button_icon_frame", 24, 12);
            Import("res_money");
            Import("res_air_capacity");
            Import("res_ground_capacity");
            Import("minimap_frame");
            Import("progress_bar_bg", 6, 6);
            Import("progress_bar_fill", 3, 2);
            Import("selection_bracket", 24, 24);
        }

        private static void Import(string name, int horizontal = 0, int vertical = 0)
        {
            string path = Folder + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("HUD texture missing: " + path);
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = new Vector4(horizontal, vertical, horizontal, vertical);
            importer.spritePixelsPerUnit = 100f;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
