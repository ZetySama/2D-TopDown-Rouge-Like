using System.IO;
using UnityEditor;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Copies legacy placeholder art into _Project/Art (originals stay in _Legacy).</summary>
    public static class LegacyArtPorter
    {
        private const string SwordSrc = "Assets/_Legacy/Player/Sword.png";
        private const string SwordDst = "Assets/_Project/Art/Weapons/weapon_sword.png";
        private const string SlashSrc = "Assets/_Legacy/Player/Slash Effect.png";
        private const string SlashDst = "Assets/_Project/Art/VFX/vfx_slash_sheet.png";

        [MenuItem("Tools/Art/Port Legacy Placeholders")]
        public static void Port()
        {
            PortSword();
            PortSlash();
            AssetDatabase.SaveAssets();
        }

        private static void PortSword()
        {
            if (!CopyAsset(SwordSrc, SwordDst)) return;
            var importer = AssetImporter.GetAtPath(SwordDst) as TextureImporter;
            if (importer == null) { Debug.LogError("[Art] No importer at " + SwordDst); return; }

            PixelArtImportPostprocessor.ApplyBasic(importer);
            importer.spriteImportMode = SpriteImportMode.Single;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = PivotRules.WeaponGripPivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            Debug.Log("[Art] Sword ported to " + SwordDst);
        }

        private static void PortSlash()
        {
            if (!CopyAsset(SlashSrc, SlashDst)) return;
            var importer = AssetImporter.GetAtPath(SlashDst) as TextureImporter;
            if (importer == null) { Debug.LogError("[Art] No importer at " + SlashDst); return; }

            PixelArtImportPostprocessor.ApplyBasic(importer);
            importer.SaveAndReimport();
            bool sliced = ArtIO.SliceGrid(SlashDst, 64, 64, 9, "vfx_slash_", new Vector2(0.5f, 0.5f));
            Debug.Log("[Art] Slash sheet ported to " + SlashDst + (sliced ? " (sliced 9x 64x64)." : " (slicing already up to date)."));
        }

        /// <summary>Copies src to dst when dst is missing. Returns false only on error.</summary>
        private static bool CopyAsset(string srcAsset, string dstAsset)
        {
            string srcAbs = ArtIO.ToAbsolute(srcAsset);
            if (!File.Exists(srcAbs)) { Debug.LogError("[Art] Legacy source missing: " + srcAsset); return false; }
            string dstAbs = ArtIO.ToAbsolute(dstAsset);
            if (!File.Exists(dstAbs))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dstAbs));
                File.Copy(srcAbs, dstAbs);
            }
            AssetDatabase.ImportAsset(dstAsset, ImportAssetOptions.ForceSynchronousImport);
            return true;
        }
    }
}
