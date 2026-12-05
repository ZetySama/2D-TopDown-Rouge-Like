using System.Collections.Generic;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>One RGBA frame. Row 0 is the BOTTOM row (Unity Texture2D convention).</summary>
    public sealed class PixelFrame
    {
        public readonly int Width;
        public readonly int Height;
        public readonly Color32[] Pixels;

        public PixelFrame(int width, int height, Color32[] pixels)
        {
            Width = width;
            Height = height;
            Pixels = pixels;
        }
    }

    /// <summary>
    /// HSV recolour in two value bands (pixels darker than OutlineValue are kept as outline). A band whose saturation is 0
    /// is left untouched; otherwise its hue is replaced and its saturation raised to at least the given value.
    /// </summary>
    public sealed class TintSpec
    {
        public float OutlineValue = 0.1f;
        public float Split = 0.5f;
        public float DarkHue, DarkSaturation, DarkValueMul = 1f;
        public float LightHue, LightSaturation, LightValueMul = 1f;
    }

    /// <summary>
    /// Pure pixel helpers for the enemy art import (cutting sheets, shared crop box, mirror, upscale, tint, synthetic death).
    /// No Unity asset access, so everything is unit-testable.
    /// </summary>
    public static class EnemyFrameOps
    {
        private const byte Opaque = 255;
        private const float DeathMinScale = 0.15f;
        private const float DeathFadeStart = 0.6f;
        private const float DeathMaxDarken = 0.5f;
        private const float DeathMinAlpha = 0.25f;

        /// <summary>Cuts one grid cell out of a sheet. Row 0 of the grid is the TOP row of the image.</summary>
        public static PixelFrame Cut(Color32[] sheet, int sheetWidth, int sheetHeight, int cellW, int cellH, int col, int row)
        {
            var px = new Color32[cellW * cellH];
            int x0 = col * cellW;
            int y0 = sheetHeight - (row + 1) * cellH;
            for (int y = 0; y < cellH; y++)
                System.Array.Copy(sheet, (y0 + y) * sheetWidth + x0, px, y * cellW, cellW);
            return new PixelFrame(cellW, cellH, px);
        }

        public static bool IsEmpty(PixelFrame f) => AlphaBounds(f).width <= 0;

        /// <summary>Bounding box of all pixels with alpha &gt; 0; width 0 when the frame is empty.</summary>
        public static RectInt AlphaBounds(PixelFrame f)
        {
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            for (int y = 0; y < f.Height; y++)
            {
                for (int x = 0; x < f.Width; x++)
                {
                    if (f.Pixels[y * f.Width + x].a == 0) continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
            if (maxX < 0) return new RectInt(0, 0, 0, 0);
            return new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        /// <summary>Union of boxes; empty boxes (width or height 0) are ignored. Returns an empty box when nothing is left.</summary>
        public static RectInt Union(IEnumerable<RectInt> boxes)
        {
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            bool any = false;
            foreach (RectInt b in boxes)
            {
                if (b.width <= 0 || b.height <= 0) continue;
                any = true;
                if (b.xMin < minX) minX = b.xMin;
                if (b.yMin < minY) minY = b.yMin;
                if (b.xMax > maxX) maxX = b.xMax;
                if (b.yMax > maxY) maxY = b.yMax;
            }
            return any ? new RectInt(minX, minY, maxX - minX, maxY - minY) : new RectInt(0, 0, 0, 0);
        }

        /// <summary>
        /// Shared crop box for a whole character: symmetric around the cell centre (so a west flip stays correct and the pivot stays
        /// the character origin), +pad on left/right/top, no pad at the bottom (feet stay on the lower edge). Clamped to the cell.
        /// </summary>
        public static RectInt CropBox(RectInt union, int cellW, int cellH, int pad)
        {
            if (union.width <= 0 || union.height <= 0) return new RectInt(0, 0, cellW, cellH);
            int cx = cellW / 2;
            int half = Mathf.Max(cx - union.xMin, union.xMax - cx) + pad;
            half = Mathf.Min(half, Mathf.Min(cx, cellW - cx));
            int top = Mathf.Min(union.yMax + pad, cellH);
            int bottom = Mathf.Max(0, union.yMin);
            return new RectInt(cx - half, bottom, half * 2, top - bottom);
        }

        /// <summary>Copies the box out of the frame (bottom-origin coordinates).</summary>
        public static PixelFrame Crop(PixelFrame f, RectInt box)
        {
            var px = new Color32[box.width * box.height];
            for (int y = 0; y < box.height; y++)
                System.Array.Copy(f.Pixels, (box.y + y) * f.Width + box.x, px, y * box.width, box.width);
            return new PixelFrame(box.width, box.height, px);
        }

        public static PixelFrame Mirror(PixelFrame f)
        {
            var px = new Color32[f.Pixels.Length];
            for (int y = 0; y < f.Height; y++)
                for (int x = 0; x < f.Width; x++)
                    px[y * f.Width + x] = f.Pixels[y * f.Width + (f.Width - 1 - x)];
            return new PixelFrame(f.Width, f.Height, px);
        }

        /// <summary>Integer nearest-neighbour upscale.</summary>
        public static PixelFrame Upscale(PixelFrame f, int factor)
        {
            if (factor <= 1) return f;
            int w = f.Width * factor, h = f.Height * factor;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                int sy = y / factor;
                for (int x = 0; x < w; x++) px[y * w + x] = f.Pixels[sy * f.Width + x / factor];
            }
            return new PixelFrame(w, h, px);
        }

        public static PixelFrame Tint(PixelFrame f, TintSpec t)
        {
            var px = new Color32[f.Pixels.Length];
            for (int i = 0; i < px.Length; i++) px[i] = TintPixel(f.Pixels[i], t);
            return new PixelFrame(f.Width, f.Height, px);
        }

        public static Color32 TintPixel(Color32 c, TintSpec t)
        {
            if (c.a == 0) return c;
            Color.RGBToHSV(new Color32(c.r, c.g, c.b, Opaque), out float h, out float s, out float v);
            if (v < t.OutlineValue) return c;

            bool dark = v < t.Split;
            float bandSat = dark ? t.DarkSaturation : t.LightSaturation;
            if (bandSat <= 0f) return c;

            float hue = dark ? t.DarkHue : t.LightHue;
            float valueMul = dark ? t.DarkValueMul : t.LightValueMul;
            Color rgb = Color.HSVToRGB(hue, Mathf.Max(s, bandSat), Mathf.Clamp01(v * valueMul));
            return new Color32((byte)Mathf.RoundToInt(rgb.r * Opaque), (byte)Mathf.RoundToInt(rgb.g * Opaque), (byte)Mathf.RoundToInt(rgb.b * Opaque), c.a);
        }

        /// <summary>Bottom-anchored vertical squash with alpha and darkening (used for synthetic death frames).</summary>
        public static PixelFrame SquashFade(PixelFrame f, float scaleY, float alpha, float darken)
        {
            var px = new Color32[f.Pixels.Length];
            for (int y = 0; y < f.Height; y++)
            {
                int sy = Mathf.FloorToInt(y / Mathf.Max(0.01f, scaleY));
                if (sy >= f.Height) continue;
                for (int x = 0; x < f.Width; x++)
                {
                    Color32 p = f.Pixels[sy * f.Width + x];
                    if (p.a == 0) continue;
                    float keep = 1f - darken;
                    px[y * f.Width + x] = new Color32((byte)(p.r * keep), (byte)(p.g * keep), (byte)(p.b * keep), (byte)Mathf.RoundToInt(p.a * alpha));
                }
            }
            return new PixelFrame(f.Width, f.Height, px);
        }

        /// <summary>Synthetic death for sheets without one: the source frame flattens into the ground, darkens and fades.</summary>
        public static List<PixelFrame> MakeDeath(PixelFrame source, int count)
        {
            var list = new List<PixelFrame>(count);
            for (int i = 0; i < count; i++)
            {
                float t = (i + 1) / (float)count;
                float scale = Mathf.Lerp(1f, DeathMinScale, t);
                float alpha = t < DeathFadeStart ? 1f : Mathf.Lerp(1f, DeathMinAlpha, (t - DeathFadeStart) / (1f - DeathFadeStart));
                list.Add(SquashFade(source, scale, alpha, DeathMaxDarken * t));
            }
            return list;
        }

        /// <summary>Removes empty frames at the end (never below one frame).</summary>
        public static List<PixelFrame> TrimTrailingEmpty(List<PixelFrame> frames)
        {
            int n = frames.Count;
            while (n > 1 && IsEmpty(frames[n - 1])) n--;
            return frames.GetRange(0, n);
        }
    }
}
