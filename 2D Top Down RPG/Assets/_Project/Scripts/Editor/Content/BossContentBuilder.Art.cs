using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Art part of <see cref="BossContentBuilder"/>: the temporary Grumhal is the armored Golem (Enemy_Galore_I) upscaled 2x
    /// (integer, nearest) with a moss-green / bark-brown tint (recipe "grumhal" in <see cref="EnemyArtRecipes"/>). No code-drawn art.
    /// Final PixelLab art replaces the frames later (same file names).
    /// </summary>
    public static partial class BossContentBuilder
    {
        /// <summary>Writes (overwrites) the Grumhal frames and returns sprites keyed "anim_index".</summary>
        private static Dictionary<string, Sprite> BuildArt()
        {
            ContentUtil.EnsureFolder(FramesDir);
            EnemyArtImporter.FrameSet set = BuildPixelLabFrames();
            if (set == null)
            {
                // Fallback: temporary tinted Golem until the PixelLab art exists in ArtSource.
                ArtRecipe recipe = EnemyArtRecipes.All[EnemyArtRecipes.GrumhalId];
                set = EnemyArtImporter.BuildFrames(recipe);
            }
            if (set == null) throw new InvalidOperationException("Grumhal source frames could not be read (see errors above).");

            var written = new HashSet<string>();
            foreach (string anim in AnimNames)
            {
                if (!set.TryGetValue(anim, out Dictionary<string, List<PixelFrame>> byDir) || !byDir.TryGetValue(EnemyArtRecipes.East, out List<PixelFrame> frames))
                    throw new InvalidOperationException("Grumhal recipe produced no '" + anim + "' frames.");
                for (int i = 0; i < frames.Count; i++)
                {
                    string path = FramePath(anim, i);
                    written.Add(Path.GetFileName(path));
                    ContentUtil.WriteIfChanged(path, ContentUtil.EncodePng(frames[i].Pixels, frames[i].Width, frames[i].Height));
                }
            }

            // Drop frames from an earlier (shorter or longer) version of the art.
            foreach (string file in Directory.GetFiles(ArtIO.ToAbsolute(FramesDir), "grumhal_*.png"))
            {
                if (written.Contains(Path.GetFileName(file))) continue;
                File.Delete(file);
                if (File.Exists(file + ".meta")) File.Delete(file + ".meta");
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EnemyArtImporter.EnsureImportSettings(FramesDir);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var sprites = new Dictionary<string, Sprite>();
            foreach (string anim in AnimNames)
            {
                for (int i = 0; ; i++)
                {
                    string path = FramePath(anim, i);
                    if (!File.Exists(ArtIO.ToAbsolute(path))) break;
                    sprites[anim + "_" + i] = ContentUtil.LoadSprite(path);
                }
            }
            return sprites;
        }

        // PixelLab object 86d10d37-d76e-49f5-9a94-c13656212478 (128x128, 1 direction): idle / attack / roar / death, 4 frames each.
        private const string PixelLabDir = "ArtSource/PixelLab/grumhal/animations";
        private static readonly (string anim, string folderPrefix)[] PixelLabMap =
        {
            ("idle", "idle_"), ("attack", "attack_"), ("telegraph", "roar_"), ("death", "death_")
        };
        private const int DeathCollapseFrames = 4;

        /// <summary>Reads the PixelLab Grumhal animations (repo ArtSource). Null when they are not there.</summary>
        private static EnemyArtImporter.FrameSet BuildPixelLabFrames()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", PixelLabDir));
            if (!Directory.Exists(root)) return null;
            var raw = new Dictionary<string, List<PixelFrame>>();
            foreach (var (anim, prefix) in PixelLabMap)
            {
                string folder = null;
                foreach (string d in Directory.GetDirectories(root))
                    if (Path.GetFileName(d).StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) { folder = Path.Combine(d, "unknown"); break; }
                if (folder == null || !Directory.Exists(folder)) { Debug.LogWarning("[BossContent] PixelLab Grumhal animation missing: " + anim); return null; }
                var frames = new List<PixelFrame>();
                string[] files = Directory.GetFiles(folder, "frame_*.png");
                Array.Sort(files, StringComparer.Ordinal);
                foreach (string f in files)
                {
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    tex.LoadImage(File.ReadAllBytes(f));
                    frames.Add(new PixelFrame(tex.width, tex.height, tex.GetPixels32()));
                    UnityEngine.Object.DestroyImmediate(tex);
                }
                if (frames.Count == 0) return null;
                raw[anim] = frames;
            }
            raw["hurt"] = new List<PixelFrame> { raw["idle"][0] };
            // The generated death barely moves; finish it with a bottom-anchored collapse + fade.
            List<PixelFrame> death = raw["death"];
            death.AddRange(EnemyFrameOps.MakeDeath(death[death.Count - 1], DeathCollapseFrames));

            // One shared crop for every frame, floor on the idle feet line (no floating).
            var all = new List<RectInt>(); var idle = new List<RectInt>();
            foreach (var kv in raw) foreach (PixelFrame f in kv.Value) { RectInt r = EnemyFrameOps.AlphaBounds(f); all.Add(r); if (kv.Key == "idle") idle.Add(r); }
            PixelFrame first = raw["idle"][0];
            RectInt box = EnemyFrameOps.CropBox(EnemyFrameOps.Union(all), first.Width, first.Height, 2);
            RectInt idleUnion = EnemyFrameOps.Union(idle);
            if (idleUnion.height > 0 && idleUnion.yMin > box.yMin) box = new RectInt(box.xMin, idleUnion.yMin, box.width, box.yMax - idleUnion.yMin);

            var set = new EnemyArtImporter.FrameSet();
            foreach (var kv in raw)
            {
                var cropped = new List<PixelFrame>(kv.Value.Count);
                foreach (PixelFrame f in kv.Value) cropped.Add(EnemyFrameOps.Crop(f, box));
                set[kv.Key] = new Dictionary<string, List<PixelFrame>> { { EnemyArtRecipes.East, cropped } };
            }
            return set;
        }
    }
}
