using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Applies pixel art import settings (PPU 16, Point, Uncompressed, no mipmaps) to project art.
    /// Runs on first import only, unless forced via the Tools/Art/Reimport Pixel Art menu.
    /// Sprite sheet slicing is never touched here.
    /// </summary>
    public class PixelArtImportPostprocessor : AssetPostprocessor
    {
        public const float PixelsPerUnit = 16f;
        private const string ProjectRoot = "Assets/_Project/Art";
        private const string ThirdPartyRoot = "Assets/ThirdParty/MysticWoods";

        private static bool s_Force;

        private void OnPreprocessTexture()
        {
            if (!PivotRules.IsPixelArtPath(assetPath)) return;
            var importer = (TextureImporter)assetImporter;
            if (!importer.importSettingsMissing && !s_Force) return;

            ApplyBasic(importer);
            if (PivotRules.IsProjectArt(assetPath))
            {
                // Unity 6 2D projects default to Multiple; single frames must keep their full canvas so animations don't jitter.
                if (!PivotRules.IsSheet(assetPath)) importer.spriteImportMode = SpriteImportMode.Single;
                ApplyPivot(importer, assetPath);
            }
        }

        /// <summary>PPU, filter, compression, mipmap, alpha and wrap settings. Safe for multi-sprite sheets.</summary>
        public static void ApplyBasic(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Sprite;
            if (importer.spriteImportMode == SpriteImportMode.None) importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
        }

        /// <summary>Applies the path-based pivot. Only meaningful for Single sprite mode.</summary>
        public static void ApplyPivot(TextureImporter importer, string path)
        {
            if (importer.spriteImportMode != SpriteImportMode.Single) return;
            PivotKind kind = PivotRules.Select(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)(kind == PivotKind.Center ? SpriteAlignment.Center
                : kind == PivotKind.BottomCenter ? SpriteAlignment.BottomCenter : SpriteAlignment.Custom);
            settings.spritePivot = PivotRules.PivotFor(kind);
            importer.SetTextureSettings(settings);
        }

        // ---- Menu entry points -------------------------------------------------------------

        [MenuItem("Tools/Art/Reimport Pixel Art")]
        public static void ReimportPixelArt()
        {
            int n = ForceReimport(new[] { ProjectRoot, ThirdPartyRoot });
            Debug.Log($"[Art] Reimported {n} texture(s) with pixel art settings.");
        }

        /// <summary>Forces the postprocessor over all textures below the given folders. Returns the texture count.</summary>
        public static int ForceReimport(string[] folders)
        {
            var existing = new List<string>();
            foreach (string f in folders) if (AssetDatabase.IsValidFolder(f)) existing.Add(f);
            if (existing.Count == 0)
            {
                Debug.LogError("[Art] None of the pixel art folders exist: " + string.Join(", ", folders));
                return 0;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", existing.ToArray());
            s_Force = true;
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (string guid in guids)
                    AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                s_Force = false;
            }
            return guids.Length;
        }
    }
}
