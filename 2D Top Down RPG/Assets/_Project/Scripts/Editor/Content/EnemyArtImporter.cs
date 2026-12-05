using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Brings the ready-made enemy sheets (Assets/New Assets, see <see cref="EnemyArtRecipes"/>) into
    /// Assets/_Project/Art/Enemies/&lt;Id&gt;/Frames as single-sprite PNGs (&lt;id&gt;_&lt;anim&gt;_&lt;dir&gt;_NN.png), then builds one AnimationClip per
    /// anim+direction and one AnimatorController per enemy. All frames of a character share one crop box so animations never jitter.
    /// Idempotent: unchanged files and assets are left alone. Menu: Tools/Art/Import Enemy Art.
    /// </summary>
    public static class EnemyArtImporter
    {
        private const string LogTag = "[EnemyArt] ";
        private const int CropPad = 2;

        /// <summary>anim -> direction -> frames.</summary>
        public sealed class FrameSet : Dictionary<string, Dictionary<string, List<PixelFrame>>> { }

        [MenuItem("Tools/Art/Import Enemy Art")]
        public static void ImportAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError(LogTag + "Exit Play Mode first.");
                return;
            }

            ContentUtil.ResetErrors();
            int written = 0;
            try
            {
                foreach (EnemySpec spec in EnemyCatalog.All)
                {
                    ArtRecipe recipe = spec.Recipe;
                    if (recipe == null) { ContentUtil.Fail("No art recipe for " + spec.Id); continue; }
                    FrameSet frames = BuildFrames(recipe);
                    if (frames == null) continue;
                    written += WriteFrames(spec, frames);
                }
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                int fixedImports = 0;
                foreach (EnemySpec spec in EnemyCatalog.All) fixedImports += EnsureImportSettings(spec);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                foreach (EnemySpec spec in EnemyCatalog.All)
                {
                    BuildClips(spec);
                    BuildController(spec);
                }
                AssetDatabase.SaveAssets();
                Debug.Log(LogTag + "Done. " + written + " frame file(s) written, " + fixedImports + " import setting(s) corrected, "
                          + EnemyCatalog.All.Count + " enemies processed, " + ContentUtil.Errors + " error(s).");
            }
            catch (Exception e)
            {
                Debug.LogError(LogTag + "Import failed: " + e);
            }
        }

        /// <summary>True when the first idle frame sprite of every enemy exists (the builder uses this to decide whether to import first).</summary>
        public static bool AllFramesPresent()
        {
            foreach (EnemySpec spec in EnemyCatalog.All)
                if (AssetDatabase.LoadAssetAtPath<Sprite>(spec.FramePath(EnemyAnims.Idle, EnemyArtRecipes.East, 0)) == null) return false;
            return true;
        }

        // ------------------------------------------------------------------ sheet -> frames

        /// <summary>
        /// Reads every sheet of a recipe and returns cropped (shared box), upscaled frames, or null when a sheet is missing.
        /// Telegraph/hurt/death/stun are derived when the recipe has no explicit source.
        /// </summary>
        public static FrameSet BuildFrames(ArtRecipe r)
        {
            var cache = new Dictionary<string, SheetData>();
            var set = new FrameSet();
            foreach (string dir in EnemyArtRecipes.Directions(r))
            {
                List<PixelFrame> idle = Read(r, r.Idle, dir, cache);
                List<PixelFrame> attack = Read(r, r.Attack, dir, cache);
                if (idle == null || attack == null) return null;
                List<PixelFrame> move = r.Move != null ? Read(r, r.Move, dir, cache) : null;
                if (r.Move != null && move == null) return null;

                List<PixelFrame> telegraph = r.Telegraph != null ? Read(r, r.Telegraph, dir, cache)
                    : attack.GetRange(0, Mathf.Min(r.TelegraphFrames, attack.Count));
                List<PixelFrame> hurt = r.Hurt != null ? Read(r, r.Hurt, dir, cache) : new List<PixelFrame> { idle[0] };
                List<PixelFrame> death = r.Death != null ? Read(r, r.Death, dir, cache) : EnemyFrameOps.MakeDeath(idle[0], r.SyntheticDeathFrames);
                List<PixelFrame> stun = r.Stun != null ? Read(r, r.Stun, dir, cache) : null;
                if (telegraph == null || hurt == null || death == null || (r.Stun != null && stun == null)) return null;

                Add(set, EnemyAnims.Idle, dir, idle);
                if (move != null) Add(set, EnemyAnims.Move, dir, move);
                Add(set, EnemyAnims.Telegraph, dir, telegraph);
                Add(set, EnemyAnims.Attack, dir, attack);
                Add(set, EnemyAnims.Hurt, dir, hurt);
                Add(set, EnemyAnims.Death, dir, death);
                if (stun != null) Add(set, EnemyAnims.Stun, dir, stun);
            }

            var bounds = new List<RectInt>();
            foreach (var byDir in set.Values)
                foreach (List<PixelFrame> frames in byDir.Values)
                    foreach (PixelFrame f in frames) bounds.Add(EnemyFrameOps.AlphaBounds(f));
            RectInt box = EnemyFrameOps.CropBox(EnemyFrameOps.Union(bounds), r.CellW, r.CellH, CropPad);

            // Feet line = lowest opaque row of the idle frames. Attack FX / synthetic frames that reach lower would
            // otherwise push the crop floor down and make the character float above its shadow.
            var idleBounds = new List<RectInt>();
            if (set.TryGetValue(EnemyAnims.Idle, out var idleByDir))
                foreach (List<PixelFrame> frames in idleByDir.Values)
                    foreach (PixelFrame f in frames) idleBounds.Add(EnemyFrameOps.AlphaBounds(f));
            RectInt idleUnion = EnemyFrameOps.Union(idleBounds);
            if (idleUnion.height > 0 && idleUnion.yMin > box.yMin)
                box = new RectInt(box.xMin, idleUnion.yMin, box.width, box.yMax - idleUnion.yMin);

            var result = new FrameSet();
            foreach (var anim in set)
            {
                var byDir = new Dictionary<string, List<PixelFrame>>();
                foreach (var dir in anim.Value)
                {
                    var cropped = new List<PixelFrame>(dir.Value.Count);
                    foreach (PixelFrame f in dir.Value) cropped.Add(EnemyFrameOps.Upscale(EnemyFrameOps.Crop(f, box), r.Scale));
                    byDir[dir.Key] = cropped;
                }
                result[anim.Key] = byDir;
            }
            return result;
        }

        private static void Add(FrameSet set, string anim, string dir, List<PixelFrame> frames)
        {
            if (!set.TryGetValue(anim, out Dictionary<string, List<PixelFrame>> byDir))
            {
                byDir = new Dictionary<string, List<PixelFrame>>();
                set[anim] = byDir;
            }
            byDir[dir] = frames;
        }

        private struct SheetData
        {
            public Color32[] Pixels;
            public int Width, Height;
        }

        private static List<PixelFrame> Read(ArtRecipe r, FrameSource[] sources, string dir, Dictionary<string, SheetData> cache)
        {
            var result = new List<PixelFrame>();
            foreach (FrameSource src in sources)
            {
                if (!TryLoadSheet(src.File, cache, out SheetData sheet)) return null;
                int cols = sheet.Width / r.CellW;
                int rows = sheet.Height / r.CellH;
                if (cols < 1 || rows < 1) { ContentUtil.Fail(r.Id + ": " + src.File + " is smaller than one " + r.CellW + "x" + r.CellH + " cell."); return null; }

                var cells = new List<PixelFrame>();
                if (r.FourDir)
                {
                    int row = EnemyArtRecipes.RowOf(dir);
                    if (row >= rows) { ContentUtil.Fail(r.Id + ": " + src.File + " has no direction row " + row); return null; }
                    for (int c = 0; c < cols; c++) cells.Add(EnemyFrameOps.Cut(sheet.Pixels, sheet.Width, sheet.Height, r.CellW, r.CellH, c, row));
                }
                else
                {
                    for (int row = 0; row < rows; row++)
                        for (int c = 0; c < cols; c++) cells.Add(EnemyFrameOps.Cut(sheet.Pixels, sheet.Width, sheet.Height, r.CellW, r.CellH, c, row));
                }
                cells = EnemyFrameOps.TrimTrailingEmpty(cells);

                int start = Mathf.Clamp(src.Start, 0, cells.Count - 1);
                int count = src.Count > 0 ? Mathf.Min(src.Count, cells.Count - start) : cells.Count - start;
                for (int i = 0; i < count; i++)
                {
                    PixelFrame f = cells[start + i];
                    if (r.MirrorSource && !r.FourDir) f = EnemyFrameOps.Mirror(f);
                    if (r.Tint != null) f = EnemyFrameOps.Tint(f, r.Tint);
                    result.Add(f);
                }
            }
            return result;
        }

        private static bool TryLoadSheet(string relativePath, Dictionary<string, SheetData> cache, out SheetData sheet)
        {
            if (cache.TryGetValue(relativePath, out sheet)) return true;
            string abs = ArtIO.ToAbsolute(EnemyArtRecipes.SourceRoot + "/" + relativePath);
            if (!File.Exists(abs)) { ContentUtil.Fail("Source sheet not found: " + abs); return false; }

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(abs))) { ContentUtil.Fail("Could not decode " + abs); return false; }
                sheet = new SheetData { Pixels = tex.GetPixels32(), Width = tex.width, Height = tex.height };
                cache[relativePath] = sheet;
                return true;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        /// <summary>Alpha bounds of an enemy's first east idle frame (inside its cropped canvas), used to size colliders and shadow.</summary>
        public static bool TryGetIdleBounds(EnemySpec spec, out RectInt bounds, out int canvasWidth, out int canvasHeight)
            => TryGetBounds(spec.FramePath(EnemyAnims.Idle, EnemyArtRecipes.East, 0), out bounds, out canvasWidth, out canvasHeight);

        /// <summary>Alpha bounds of a PNG asset (bottom-origin pixels) and its canvas size. False when the file is missing or empty.</summary>
        public static bool TryGetBounds(string assetPath, out RectInt bounds, out int canvasWidth, out int canvasHeight)
        {
            bounds = new RectInt(0, 0, 0, 0);
            canvasWidth = canvasHeight = 0;
            string abs = ArtIO.ToAbsolute(assetPath);
            if (!File.Exists(abs)) return false;

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(abs))) return false;
                var frame = new PixelFrame(tex.width, tex.height, tex.GetPixels32());
                bounds = EnemyFrameOps.AlphaBounds(frame);
                canvasWidth = tex.width;
                canvasHeight = tex.height;
                return bounds.width > 0;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        // ------------------------------------------------------------------ files and import settings

        private static int WriteFrames(EnemySpec spec, FrameSet frames)
        {
            int written = 0;
            var expected = new HashSet<string>();
            foreach (var anim in frames)
            {
                foreach (var dir in anim.Value)
                {
                    for (int i = 0; i < dir.Value.Count; i++)
                    {
                        string path = spec.FramePath(anim.Key, dir.Key, i);
                        expected.Add(Path.GetFileName(path));
                        PixelFrame f = dir.Value[i];
                        if (ContentUtil.WriteIfChanged(path, ContentUtil.EncodePng(f.Pixels, f.Width, f.Height))) written++;
                    }
                }
            }

            // Drop frames of an earlier import that no longer exist (e.g. a shorter animation).
            string framesAbs = ArtIO.ToAbsolute(spec.FramesDir);
            if (Directory.Exists(framesAbs))
            {
                foreach (string file in Directory.GetFiles(framesAbs, spec.Id + "_*.png"))
                {
                    if (expected.Contains(Path.GetFileName(file))) continue;
                    File.Delete(file);
                    if (File.Exists(file + ".meta")) File.Delete(file + ".meta");
                }
            }
            return written;
        }

        /// <summary>Single sprite, PPU 16, point filter, uncompressed, bottom-center pivot. Returns how many importers were corrected.</summary>
        private static int EnsureImportSettings(EnemySpec spec) => EnsureImportSettings(spec.FramesDir);

        /// <summary>Applies the single-frame pixel art settings to every texture below a frames folder.</summary>
        public static int EnsureImportSettings(string framesDir)
        {
            int corrected = 0;
            if (!AssetDatabase.IsValidFolder(framesDir)) return 0;
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { framesDir });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                if (!NeedsFix(importer)) continue;

                PixelArtImportPostprocessor.ApplyBasic(importer);
                importer.spriteImportMode = SpriteImportMode.Single;
                PixelArtImportPostprocessor.ApplyPivot(importer, path);
                importer.SaveAndReimport();
                corrected++;
            }
            return corrected;
        }

        private static bool NeedsFix(TextureImporter importer)
        {
            if (importer.textureType != TextureImporterType.Sprite) return true;
            if (importer.spriteImportMode != SpriteImportMode.Single) return true;
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, PixelArtImportPostprocessor.PixelsPerUnit)) return true;
            if (importer.filterMode != FilterMode.Point) return true;
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) return true;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            return settings.spriteAlignment != (int)SpriteAlignment.BottomCenter;
        }

        // ------------------------------------------------------------------ clips and controller

        private static IEnumerable<string> AnimsOf(EnemySpec spec)
        {
            foreach (string anim in EnemyAnims.All) yield return anim;
            if (spec.Recipe != null && spec.Recipe.Stun != null) yield return EnemyAnims.Stun;
        }

        private static void BuildClips(EnemySpec spec)
        {
            ContentUtil.EnsureFolder(spec.AnimDir);
            foreach (string dir in EnemyArtRecipes.Directions(spec.Recipe))
            {
                foreach (string anim in AnimsOf(spec))
                {
                    var sprites = new List<Sprite>();
                    for (int i = 0; ; i++)
                    {
                        string path = spec.FramePath(anim, dir, i);
                        if (!File.Exists(ArtIO.ToAbsolute(path))) break;
                        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                        if (sprite == null) { ContentUtil.Fail("Sprite not loadable: " + path); break; }
                        sprites.Add(sprite);
                    }
                    if (sprites.Count == 0) { ContentUtil.Fail(spec.Id + ": no sprites for clip " + anim + "_" + dir); continue; }

                    string clipPath = spec.ClipPath(anim, dir);
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                    if (clip == null)
                    {
                        clip = new AnimationClip { name = Path.GetFileNameWithoutExtension(clipPath) };
                        AssetDatabase.CreateAsset(clip, clipPath);
                    }

                    float fps = EnemyAnims.Fps(anim);
                    clip.frameRate = fps;
                    var binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
                    var keys = new ObjectReferenceKeyframe[sprites.Count];
                    for (int i = 0; i < sprites.Count; i++)
                        keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = sprites[i] };
                    AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

                    AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                    settings.loopTime = EnemyAnims.Loops(anim);
                    settings.stopTime = sprites.Count / fps;
                    AnimationUtility.SetAnimationClipSettings(clip, settings);
                    EditorUtility.SetDirty(clip);
                }
            }
        }

        private static void BuildController(EnemySpec spec)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(spec.ControllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(spec.ControllerPath);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            string[] dirs = EnemyArtRecipes.Directions(spec.Recipe);
            AnimatorState defaultState = null;
            foreach (string dir in dirs)
            {
                foreach (string anim in AnimsOf(spec))
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(spec.ClipPath(anim, dir));
                    if (clip == null) { ContentUtil.Fail(spec.Id + ": clip missing for state " + anim + "_" + dir); continue; }

                    string stateName = anim + "_" + dir;
                    AnimatorState state = null;
                    foreach (ChildAnimatorState cs in sm.states) if (cs.state.name == stateName) { state = cs.state; break; }
                    if (state == null) state = sm.AddState(stateName);
                    state.motion = clip;
                    if (anim == EnemyAnims.Idle && dir == dirs[0]) defaultState = state;
                }
            }
            if (defaultState != null) sm.defaultState = defaultState;
            EditorUtility.SetDirty(controller);
        }
    }
}
