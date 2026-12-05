using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Tiny RGBA canvas for generated pixel art. Origin is bottom-left (same as Texture2D).</summary>
    public sealed class PixelCanvas
    {
        public readonly int Width;
        public readonly int Height;
        public readonly Color32[] Pixels;

        public PixelCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            Pixels = new Color32[width * height];
        }

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public void Set(int x, int y, Color32 c)
        {
            if (InBounds(x, y)) Pixels[y * Width + x] = c;
        }

        public Color32 Get(int x, int y) => InBounds(x, y) ? Pixels[y * Width + x] : default;

        /// <summary>Inclusive rectangle fill.</summary>
        public void FillRect(int x0, int y0, int x1, int y1, Color32 c)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    Set(x, y, c);
        }

        public void FillEllipse(float cx, float cy, float rx, float ry, Color32 c)
        {
            if (rx <= 0f || ry <= 0f) return;
            int x0 = Mathf.FloorToInt(cx - rx), x1 = Mathf.CeilToInt(cx + rx);
            int y0 = Mathf.FloorToInt(cy - ry), y1 = Mathf.CeilToInt(cy + ry);
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f - cx) / rx;
                    float dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Set(x, y, c);
                }
            }
        }

        /// <summary>Paints a 1 px outline on transparent pixels that touch an opaque pixel (4-neighbourhood).</summary>
        public void Outline(Color32 c)
        {
            var source = (Color32[])Pixels.Clone();
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (source[y * Width + x].a != 0) continue;
                    if (Opaque(source, x - 1, y) || Opaque(source, x + 1, y) || Opaque(source, x, y - 1) || Opaque(source, x, y + 1))
                        Pixels[y * Width + x] = c;
                }
            }
        }

        public int OpaqueCount()
        {
            int n = 0;
            for (int i = 0; i < Pixels.Length; i++) if (Pixels[i].a != 0) n++;
            return n;
        }

        private bool Opaque(Color32[] src, int x, int y) => InBounds(x, y) && src[y * Width + x].a != 0;
    }
}
