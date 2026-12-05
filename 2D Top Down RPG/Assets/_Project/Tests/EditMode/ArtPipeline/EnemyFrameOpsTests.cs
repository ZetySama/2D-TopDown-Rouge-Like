using System.Collections.Generic;
using EmberWick.Roguelite.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace EmberWick.Roguelite.Tests.EditorTools
{
    public class EnemyFrameOpsTests
    {
        private static PixelFrame Frame(int w, int h, params Vector2Int[] opaque)
        {
            var px = new Color32[w * h];
            foreach (Vector2Int p in opaque) px[p.y * w + p.x] = new Color32(200, 100, 50, 255);
            return new PixelFrame(w, h, px);
        }

        [Test] public void AlphaBounds_FindsTightBox()
        {
            RectInt b = EnemyFrameOps.AlphaBounds(Frame(16, 16, new Vector2Int(3, 2), new Vector2Int(9, 7)));
            Assert.AreEqual(new RectInt(3, 2, 7, 6), b);
        }

        [Test] public void AlphaBounds_EmptyFrameHasZeroWidth()
        {
            Assert.AreEqual(0, EnemyFrameOps.AlphaBounds(Frame(8, 8)).width);
            Assert.IsTrue(EnemyFrameOps.IsEmpty(Frame(8, 8)));
        }

        [Test] public void Union_CoversAllBoxes_AndIgnoresEmpty()
        {
            var boxes = new List<RectInt> { new RectInt(4, 1, 4, 4), new RectInt(0, 0, 0, 0), new RectInt(10, 3, 2, 6) };
            RectInt u = EnemyFrameOps.Union(boxes);
            Assert.AreEqual(4, u.xMin);
            Assert.AreEqual(12, u.xMax);
            Assert.AreEqual(1, u.yMin);
            Assert.AreEqual(9, u.yMax);
        }

        [Test] public void Union_OfNothing_IsEmpty()
        {
            Assert.AreEqual(0, EnemyFrameOps.Union(new List<RectInt>()).width);
        }

        [Test] public void CropBox_IsSymmetricAroundCellCentre_PadsSidesAndTop_KeepsFeetOnBottom()
        {
            // 64 px cell, centre 32. Content spans x 20..40 (further left than right), y 5..30.
            RectInt box = EnemyFrameOps.CropBox(new RectInt(20, 5, 20, 25), 64, 64, 2);
            Assert.AreEqual(32, box.x + box.width / 2, "box must stay centred on the cell centre");
            Assert.LessOrEqual(box.xMin, 18);
            Assert.GreaterOrEqual(box.xMax, 42);
            Assert.AreEqual(5, box.yMin, "no padding below the feet");
            Assert.AreEqual(32, box.yMax, "2 px padding on top");
        }

        [Test] public void CropBox_NeverLeavesTheCell()
        {
            RectInt box = EnemyFrameOps.CropBox(new RectInt(0, 0, 64, 64), 64, 64, 2);
            Assert.AreEqual(new RectInt(0, 0, 64, 64), box);
        }

        [Test] public void CropBox_OfEmptyUnion_IsWholeCell()
        {
            Assert.AreEqual(new RectInt(0, 0, 48, 32), EnemyFrameOps.CropBox(new RectInt(0, 0, 0, 0), 48, 32, 2));
        }

        [Test] public void SameBox_AppliedToDifferentFrames_KeepsAllFramesTheSameSize()
        {
            PixelFrame a = Frame(32, 32, new Vector2Int(10, 0), new Vector2Int(14, 6));
            PixelFrame b = Frame(32, 32, new Vector2Int(18, 0), new Vector2Int(24, 12));
            RectInt box = EnemyFrameOps.CropBox(EnemyFrameOps.Union(new[] { EnemyFrameOps.AlphaBounds(a), EnemyFrameOps.AlphaBounds(b) }), 32, 32, 2);
            PixelFrame ca = EnemyFrameOps.Crop(a, box), cb = EnemyFrameOps.Crop(b, box);
            Assert.AreEqual(ca.Width, cb.Width);
            Assert.AreEqual(ca.Height, cb.Height);
            Assert.AreEqual(box.width * box.height, ca.Pixels.Length);
            // Pixel at the same cell position stays at the same crop position (no per-frame shift).
            Assert.AreEqual(255, ca.Pixels[0 * ca.Width + (10 - box.x)].a);
        }

        [Test] public void Mirror_FlipsHorizontally()
        {
            PixelFrame m = EnemyFrameOps.Mirror(Frame(8, 2, new Vector2Int(1, 0)));
            Assert.AreEqual(255, m.Pixels[6].a);
            Assert.AreEqual(0, m.Pixels[1].a);
        }

        [Test] public void Upscale_IsIntegerNearest()
        {
            PixelFrame f = EnemyFrameOps.Upscale(Frame(2, 2, new Vector2Int(1, 1)), 2);
            Assert.AreEqual(4, f.Width);
            Assert.AreEqual(4, f.Height);
            Assert.AreEqual(255, f.Pixels[2 * 4 + 2].a);
            Assert.AreEqual(255, f.Pixels[3 * 4 + 3].a);
            Assert.AreEqual(0, f.Pixels[0].a);
        }

        [Test] public void TrimTrailingEmpty_KeepsAtLeastOneFrame()
        {
            var frames = new List<PixelFrame> { Frame(4, 4), Frame(4, 4) };
            Assert.AreEqual(1, EnemyFrameOps.TrimTrailingEmpty(frames).Count);
            var mixed = new List<PixelFrame> { Frame(4, 4, new Vector2Int(1, 1)), Frame(4, 4), Frame(4, 4, new Vector2Int(2, 2)), Frame(4, 4) };
            Assert.AreEqual(3, EnemyFrameOps.TrimTrailingEmpty(mixed).Count);
        }

        [Test] public void MakeDeath_ProducesRequestedFramesAndShrinksBottomAnchored()
        {
            PixelFrame src = Frame(8, 8, new Vector2Int(3, 0), new Vector2Int(3, 7));
            List<PixelFrame> death = EnemyFrameOps.MakeDeath(src, 5);
            Assert.AreEqual(5, death.Count);
            RectInt last = EnemyFrameOps.AlphaBounds(death[4]);
            Assert.AreEqual(0, last.yMin, "stays on the ground");
            Assert.Less(last.height, 8);
        }

        [Test] public void Tint_KeepsOutlineAndTransparency_AndRecoloursBodyPixels()
        {
            var tint = new TintSpec { Split = 0.5f, DarkHue = 0.3f, DarkSaturation = 0.6f };
            Color32 outline = new Color32(10, 10, 10, 255);
            Assert.AreEqual(outline, EnemyFrameOps.TintPixel(outline, tint));
            Color32 clear = new Color32(80, 80, 120, 0);
            Assert.AreEqual(clear, EnemyFrameOps.TintPixel(clear, tint));
            Color32 body = EnemyFrameOps.TintPixel(new Color32(70, 70, 110, 255), tint);
            Assert.Greater(body.g, body.r, "hue moved towards green");
            Assert.AreEqual(255, body.a);
        }

        [Test] public void Catalog_EveryEnemyHasARecipe_AndPascalNamesMatchAssetNames()
        {
            foreach (EnemySpec spec in EnemyCatalog.All) Assert.IsNotNull(spec.Recipe, spec.Id);
            Assert.AreEqual("BlackWolf", EnemyCatalog.ToPascal(EnemyCatalog.BlackWolf));
            Assert.AreEqual("StoneGolem", EnemyCatalog.ToPascal(EnemyCatalog.StoneGolem));
            Assert.AreEqual("Boar", EnemyCatalog.ToPascal(EnemyCatalog.Boar));
            Assert.IsNotNull(EnemyArtRecipes.All[EnemyArtRecipes.GrumhalId]);
        }

        [Test] public void Rat_IsBuiltBeforeTheSummoner()
        {
            int rat = -1, witch = -1;
            for (int i = 0; i < EnemyCatalog.All.Count; i++)
            {
                if (EnemyCatalog.All[i].Id == EnemyCatalog.Rat) rat = i;
                if (EnemyCatalog.All[i].Id == EnemyCatalog.WitchDoctor) witch = i;
            }
            Assert.GreaterOrEqual(rat, 0);
            Assert.Less(rat, witch);
        }
    }
}
