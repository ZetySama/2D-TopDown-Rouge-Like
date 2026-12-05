using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Generates simple code-drawn placeholder sprites (no anti-aliasing). Existing files are kept.</summary>
    public static class PlaceholderSpriteGenerator
    {
        private static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

        [MenuItem("Tools/Art/Generate Placeholder Sprites")]
        public static void Generate()
        {
            int made = 0;
            made += Write("Assets/_Project/Art/VFX/vfx_hit_spark_sheet.png", DrawHitSparkSheet(), 16, 16, 5, "vfx_hit_spark_") ? 1 : 0;
            made += Write("Assets/_Project/Art/VFX/vfx_dust_puff_sheet.png", DrawDustSheet(), 16, 16, 5, "vfx_dust_puff_") ? 1 : 0;
            made += Write("Assets/_Project/Art/VFX/vfx_pixel_1x1.png", DrawPixel(), 0, 0, 0, null) ? 1 : 0;
            made += Write("Assets/_Project/Art/Characters/shadow_blob.png", DrawShadow(), 0, 0, 0, null) ? 1 : 0;
            made += Write("Assets/_Project/Art/Enemies/Placeholders/enemy_dummy.png", DrawDummy(), 0, 0, 0, null) ? 1 : 0;
            AssetDatabase.SaveAssets();
            Debug.Log($"[Art] Placeholder sprites generated: {made} new file(s) (existing files are kept).");
        }

        private static bool Write(string assetPath, Texture2D tex, int cellW, int cellH, int cells, string prefix)
        {
            try
            {
                string abs = ArtIO.ToAbsolute(assetPath);
                bool isNew = !File.Exists(abs);
                if (isNew)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(abs));
                    File.WriteAllBytes(abs, tex.EncodeToPNG());
                }
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                if (cells > 0) ArtIO.SliceGrid(assetPath, cellW, cellH, cells, prefix, new Vector2(0.5f, 0.5f));
                return isNew;
            }
            catch (Exception e)
            {
                Debug.LogError("[Art] Failed to write " + assetPath + ": " + e.Message);
                return false;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        private static Texture2D NewTex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = Clear;
            t.SetPixels(px);
            return t;
        }

        /// <summary>5 frames of 16x16: expanding 8-ray star, white to yellow, fading.</summary>
        private static Texture2D DrawHitSparkSheet()
        {
            var t = NewTex(80, 16);
            for (int f = 0; f < 5; f++)
            {
                float r = 2f + f * 1.4f;
                float inner = f >= 3 ? r * 0.45f : 0f;
                Color col = Color.Lerp(Color.white, new Color(1f, 0.85f, 0.15f), f / 4f);
                col.a = 1f - f * 0.15f;
                for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    float px = x + 0.5f - 8f, py = y + 0.5f - 8f;
                    float d = Mathf.Sqrt(px * px + py * py);
                    bool ray = Mathf.Abs(px) < 0.75f || Mathf.Abs(py) < 0.75f || Mathf.Abs(Mathf.Abs(px) - Mathf.Abs(py)) < 0.75f;
                    if (ray && d <= r && d >= inner) t.SetPixel(f * 16 + x, y, col);
                }
            }
            t.Apply();
            return t;
        }

        /// <summary>5 frames of 16x16: expanding gray ring, fading.</summary>
        private static Texture2D DrawDustSheet()
        {
            var t = NewTex(80, 16);
            for (int f = 0; f < 5; f++)
            {
                float r = 2f + f * 1.2f;
                var col = new Color(0.72f, 0.72f, 0.72f, 1f - f * 0.17f);
                for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    float px = x + 0.5f - 8f, py = y + 0.5f - 8f;
                    float d = Mathf.Sqrt(px * px + py * py);
                    if (Mathf.Abs(d - r) <= 0.8f) t.SetPixel(f * 16 + x, y, col);
                }
            }
            t.Apply();
            return t;
        }

        private static Texture2D DrawPixel()
        {
            var t = NewTex(1, 1);
            t.SetPixel(0, 0, Color.white);
            t.Apply();
            return t;
        }

        /// <summary>16x6 semi-transparent black ellipse.</summary>
        private static Texture2D DrawShadow()
        {
            var t = NewTex(16, 6);
            var col = new Color(0f, 0f, 0f, 0.5f);
            for (int y = 0; y < 6; y++)
            for (int x = 0; x < 16; x++)
            {
                float nx = (x + 0.5f - 8f) / 8f, ny = (y + 0.5f - 3f) / 3f;
                if (nx * nx + ny * ny <= 1f) t.SetPixel(x, y, col);
            }
            t.Apply();
            return t;
        }

        /// <summary>32x32 training dummy: brown log with a red/white target.</summary>
        private static Texture2D DrawDummy()
        {
            var t = NewTex(32, 32);
            var outline = new Color(0.20f, 0.11f, 0.05f, 1f);
            var wood = new Color(0.55f, 0.35f, 0.18f, 1f);
            var woodDark = new Color(0.42f, 0.26f, 0.12f, 1f);
            var red = new Color(0.85f, 0.15f, 0.15f, 1f);
            var white = new Color(0.95f, 0.92f, 0.85f, 1f);

            for (int y = 2; y < 30; y++)
            for (int x = 8; x < 24; x++)
            {
                bool edge = x == 8 || x == 23 || y == 2 || y == 29;
                t.SetPixel(x, y, edge ? outline : (x < 12 ? woodDark : wood));
            }
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float dx = x + 0.5f - 16f, dy = y + 0.5f - 18f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d <= 3f) t.SetPixel(x, y, red);
                else if (d <= 5f) t.SetPixel(x, y, white);
                else if (d <= 7f) t.SetPixel(x, y, red);
            }
            t.Apply();
            return t;
        }
    }
}
