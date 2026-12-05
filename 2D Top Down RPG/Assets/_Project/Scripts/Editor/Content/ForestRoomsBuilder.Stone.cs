using System.Collections.Generic;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Stone masonry composer of <see cref="ForestRoomsBuilder"/>. Copies (never draws) pixels of the MysticWoods <c>walls.png</c> cobble wall
    /// into single, outline-complete sprites: tall/short pillar, castle gate (two towers + lintel over a 3 tile opening) and gate pier.
    /// The old pillar cap was a separate crop with a black door-slot and cut outlines, which made the pillars look detached.
    /// </summary>
    public static partial class ForestRoomsBuilder
    {
        // Source layout of the cobble wall block in walls.png (rows measured from the TOP of the 128x128 sheet).
        private const int WallTopRow = 57;        // first row of the light top face (rounded stone tops)
        private const int WallTopRows = 7;        // rows of the top face
        private const int WallBodyRow = 64;       // first row of the dark body
        private const int WallBodyRows = 31;      // body rows 64..94
        private const int WallBottomRow = 95;     // bottom outline row
        private const int WallLeftOutline = 16;   // outline column of the 3-tile wall piece (left)
        private const int WallRightOutline = 63;  // outline column of the 3-tile wall piece (right)
        private const int WallInteriorX = 17;     // first interior column
        private const int WallPeriod = 32;        // horizontal repeat of the brick pattern

        private const int TilePx = 16;
        private const int GateTiles = 9;          // total width: tower 3 + opening 3 + tower 3
        private const int GateTowerPx = 48;
        private const int GateOpeningPx = 48;
        private const int GateHeightTiles = 5;
        private const int GateLintelPx = 32;
        private const int PierTiles = 3;
        private const int PillarTallPx = 48;
        private const int PillarShortPx = 24;
        private const byte GateDarkMax = 150;     // darkness inside the opening (alpha of black at the back wall)
        private static readonly byte[] LintelShadow = { 120, 80, 40 };

        private static string PillarArt(bool shortBody) => PropArt(shortBody ? "prop_pillar_s" : "prop_pillar");
        private static string GateArt => PropArt("gate_front");
        private static string PierArt => PropArt("gate_pier");

        private static Color32[] _wallSrc;
        private static int _wallW, _wallH;

        /// <summary>Builds the composed stone sprites and appends them to <paramref name="crops"/> so they get imported like the crops.</summary>
        private static void ComposeStone(List<CropDef> crops, HashSet<string> written)
        {
            Texture2D tex = ReadTexture(MwWalls);
            if (tex == null) return;
            _wallSrc = tex.GetPixels32();
            _wallW = tex.width;
            _wallH = tex.height;
            Object.DestroyImmediate(tex);

            // Pillars: a single slab 16 px wide; outlines on both sides, light top face, dark body.
            WriteComposed(PillarArt(false), TilePx, PillarTallPx, dst => DrawSlab(dst, TilePx, PillarTallPx, 0, 0, TilePx, PillarTallPx), crops, written);
            WriteComposed(PillarArt(true), TilePx, PillarShortPx, dst => DrawSlab(dst, TilePx, PillarShortPx, 0, 0, TilePx, PillarShortPx), crops, written);

            // Side-exit pier: 3x3 tile block.
            int pier = PierTiles * TilePx;
            WriteComposed(PierArt, pier, pier, dst => DrawSlab(dst, pier, pier, 0, 0, pier, pier), crops, written);

            // Front gate: lintel across the whole width, two towers, shadow gradient inside the opening.
            int gw = GateTiles * TilePx, gh = GateHeightTiles * TilePx;
            WriteComposed(GateArt, gw, gh, dst =>
            {
                DrawSlab(dst, gw, gh, 0, 0, gw, GateLintelPx);
                DrawSlab(dst, gw, gh, 0, 0, GateTowerPx, gh);
                DrawSlab(dst, gw, gh, gw - GateTowerPx, 0, GateTowerPx, gh);
                ShadeOpening(dst, gw, gh, GateTowerPx, GateOpeningPx);
            }, crops, written);
            _wallSrc = null;
        }

        private static void WriteComposed(string path, int w, int h, System.Action<Color32[]> draw, List<CropDef> crops, HashSet<string> written)
        {
            var px = new Color32[w * h];
            draw(px);
            if (ContentUtil.WriteIfChanged(path, ContentUtil.EncodePng(px, w, h))) written.Add(path);
            crops.Add(new CropDef { Output = path, Pivot = PivotBottom, Ppu = PixelsPerUnit });
        }

        private static Color32 WallPixel(int x, int yFromTop)
        {
            return _wallSrc[(_wallH - 1 - yFromTop) * _wallW + x];
        }

        /// <summary>
        /// Stamps a cobble slab of <paramref name="w"/> x <paramref name="h"/> px with its top-left corner at (x0, y0) measured from the top of
        /// the destination. Opaque source pixels overwrite, transparent ones keep what is underneath (rounded stone tops).
        /// </summary>
        private static void DrawSlab(Color32[] dst, int dw, int dh, int x0, int y0, int w, int h)
        {
            for (int dy = 0; dy < h; dy++)
            {
                int sy = dy < WallTopRows ? WallTopRow + dy : dy == h - 1 ? WallBottomRow : WallBodyRow + (dy - WallTopRows) % WallBodyRows;
                int ty = y0 + dy;
                if (ty < 0 || ty >= dh) continue;
                for (int dx = 0; dx < w; dx++)
                {
                    int sx = dx == 0 ? WallLeftOutline : dx == w - 1 ? WallRightOutline : WallInteriorX + (dx - 1) % WallPeriod;
                    int tx = x0 + dx;
                    if (tx < 0 || tx >= dw) continue;
                    Color32 p = WallPixel(sx, sy);
                    if (p.a == 0) continue;
                    dst[(dh - 1 - ty) * dw + tx] = p;
                }
            }
        }

        /// <summary>Darkens the doorway: a soft shadow under the lintel and a black gradient that deepens towards the back wall.</summary>
        private static void ShadeOpening(Color32[] dst, int dw, int dh, int x0, int width)
        {
            int rows = dh - GateLintelPx;
            for (int r = 0; r < rows; r++)
            {
                int ty = GateLintelPx + r;
                float depth = 1f - r / (float)(rows - 1);
                byte a = (byte)Mathf.RoundToInt(GateDarkMax * depth);
                if (r < LintelShadow.Length) a = (byte)Mathf.Max(a, LintelShadow[r]);
                for (int x = x0; x < x0 + width; x++) dst[(dh - 1 - ty) * dw + x] = new Color32(0, 0, 0, a);
            }
        }
    }
}
