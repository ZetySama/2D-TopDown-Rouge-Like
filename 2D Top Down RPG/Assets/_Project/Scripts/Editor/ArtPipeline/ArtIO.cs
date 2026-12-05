using System.IO;
using UnityEditor;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>File and import helpers shared by the art pipeline tools.</summary>
    public static class ArtIO
    {
        /// <summary>Repository root (two levels above Assets).</summary>
        public static string RepoRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        /// <summary>Absolute path of a project-relative asset path ("Assets/...").</summary>
        public static string ToAbsolute(string assetPath)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
        }

        /// <summary>Copies a file when the destination is missing or differs. Returns true if written.</summary>
        public static bool CopyIfChanged(string srcAbs, string dstAbs)
        {
            if (!File.Exists(srcAbs)) { Debug.LogError("[Art] Source file not found: " + srcAbs); return false; }
            Directory.CreateDirectory(Path.GetDirectoryName(dstAbs));
            if (File.Exists(dstAbs))
            {
                var a = new FileInfo(srcAbs);
                var b = new FileInfo(dstAbs);
                if (a.Length == b.Length && System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(srcAbs), File.ReadAllBytes(dstAbs))) return false;
            }
            File.Copy(srcAbs, dstAbs, true);
            return true;
        }

        /// <summary>Slices a texture into a regular grid of equal cells (single row/grid, top-left first) using the importer's serialized sprite sheet.</summary>
        private const long InternalIdBase = 21300000;

        public static bool SliceGrid(string assetPath, int cellW, int cellH, int count, string namePrefix, Vector2 pivot)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) { Debug.LogError("[Art] No TextureImporter at " + assetPath); return false; }

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (tex == null) { Debug.LogError("[Art] Texture not loadable: " + assetPath); return false; }

            // Idempotent: skip when slicing already matches.
            if (importer.spriteImportMode == SpriteImportMode.Multiple && SlicingMatches(importer, cellW, cellH, count, namePrefix)) return false;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;

            int cols = Mathf.Max(1, tex.width / cellW);
            var so = new SerializedObject(importer);
            SerializedProperty sprites = so.FindProperty("m_SpriteSheet.m_Sprites");
            if (sprites == null) { Debug.LogError("[Art] m_SpriteSheet.m_Sprites not found on importer."); return false; }
            sprites.arraySize = count;
            var seenIds = new System.Collections.Generic.HashSet<string>();
            var seenInternal = new System.Collections.Generic.HashSet<long>();

            for (int i = 0; i < count; i++)
            {
                int col = i % cols;
                int row = i / cols;
                float x = col * cellW;
                float y = tex.height - (row + 1) * cellH; // rect origin is bottom-left
                SerializedProperty e = sprites.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("m_Name").stringValue = namePrefix + i.ToString("00");
                e.FindPropertyRelative("m_Rect").rectValue = new Rect(x, y, cellW, cellH);
                e.FindPropertyRelative("m_Alignment").intValue = (int)SpriteAlignment.Custom;
                e.FindPropertyRelative("m_Pivot").vector2Value = pivot;
                e.FindPropertyRelative("m_Border").vector4Value = Vector4.zero;
                // Growing the array copies the last element, so ids must be checked for duplicates, not just emptiness.
                SerializedProperty id = e.FindPropertyRelative("m_SpriteID");
                if (id != null && (string.IsNullOrEmpty(id.stringValue) || !seenIds.Add(id.stringValue)))
                {
                    id.stringValue = GUID.Generate().ToString();
                    seenIds.Add(id.stringValue);
                }
                SerializedProperty internalId = e.FindPropertyRelative("m_InternalID");
                if (internalId != null && (internalId.longValue == 0 || !seenInternal.Add(internalId.longValue)))
                {
                    long fresh = InternalIdBase + i + 1;
                    while (!seenInternal.Add(fresh)) fresh++;
                    internalId.longValue = fresh;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            importer.SaveAndReimport();
            return true;
        }

        private static bool SlicingMatches(TextureImporter importer, int cellW, int cellH, int count, string namePrefix)
        {
            var so = new SerializedObject(importer);
            SerializedProperty sprites = so.FindProperty("m_SpriteSheet.m_Sprites");
            if (sprites == null || sprites.arraySize != count) return false;
            for (int i = 0; i < count; i++)
            {
                SerializedProperty e = sprites.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("m_Name").stringValue != namePrefix + i.ToString("00")) return false;
                Rect r = e.FindPropertyRelative("m_Rect").rectValue;
                if (!Mathf.Approximately(r.width, cellW) || !Mathf.Approximately(r.height, cellH)) return false;
            }
            return true;
        }
    }
}
