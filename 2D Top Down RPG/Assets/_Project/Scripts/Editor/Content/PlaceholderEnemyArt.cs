using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Pure pixel renderer for the placeholder enemies (thorn_spitter, bark_brute, spore_mother, sprout_minion).
    /// Each animation has a fixed frame count; the frame differs from its neighbours so motion is readable.
    /// Telegraph and hurt reuse attack frame 0 and idle frame 0 (decided by the importer).
    /// </summary>
    public static class PlaceholderEnemyArt
    {
        public const int IdleFrames = 2;
        public const int MoveFrames = 2;
        public const int AttackFrames = 2;
        public const int DeathFrames = 3;

        private const int Margin = 2;
        private static readonly Color32 OutlineColor = new Color32(22, 16, 26, 255);
        private static readonly float[] DeathScale = { 0.85f, 0.55f, 0.3f };
        private static readonly float[] DeathScatter = { 0.35f, 0.6f, 0.85f };

        private struct Pose
        {
            public int Bob;
            public float Sx;
            public float Sy;
            public int Attack; // 0 none, 1 wind-up, 2 strike
            public bool Dead;
            public int DeathFrame;
        }

        public static bool Handles(string id)
        {
            return id == EnemyCatalog.ThornSpitter || id == EnemyCatalog.BarkBrute
                || id == EnemyCatalog.SporeMother || id == EnemyCatalog.SproutMinion;
        }

        public static int SizeOf(string id)
        {
            switch (id)
            {
                case EnemyCatalog.ThornSpitter: return 32;
                case EnemyCatalog.BarkBrute: return 48;
                case EnemyCatalog.SporeMother: return 40;
                case EnemyCatalog.SproutMinion: return 20;
                default: return 0;
            }
        }

        /// <summary>Frame count of a generated animation (idle, move, attack, death); 0 for anything else.</summary>
        public static int FrameCount(string anim)
        {
            switch (anim)
            {
                case EnemyAnims.Idle: return IdleFrames;
                case EnemyAnims.Move: return MoveFrames;
                case EnemyAnims.Attack: return AttackFrames;
                case EnemyAnims.Death: return DeathFrames;
                default: return 0;
            }
        }

        /// <summary>Renders one frame (size x size, bottom-left origin). Returns null for unknown ids or animations.</summary>
        public static Color32[] Render(string id, string anim, int frame)
        {
            int size = SizeOf(id);
            int count = FrameCount(anim);
            if (size == 0 || count == 0 || frame < 0 || frame >= count) return null;

            var canvas = new PixelCanvas(size, size);
            Pose pose = MakePose(anim, frame);
            switch (id)
            {
                case EnemyCatalog.ThornSpitter: DrawThornSpitter(canvas, pose); break;
                case EnemyCatalog.BarkBrute: DrawBarkBrute(canvas, pose); break;
                case EnemyCatalog.SporeMother: DrawSporeMother(canvas, pose); break;
                default: DrawSproutMinion(canvas, pose); break;
            }
            canvas.Outline(OutlineColor);
            return canvas.Pixels;
        }

        private static Pose MakePose(string anim, int frame)
        {
            var p = new Pose { Sx = 1f, Sy = 1f };
            switch (anim)
            {
                case EnemyAnims.Idle:
                    if (frame == 1) { p.Sy = 1.08f; p.Sx = 0.96f; }
                    break;
                case EnemyAnims.Move:
                    if (frame == 1) { p.Bob = 2; p.Sy = 1.1f; p.Sx = 0.94f; }
                    else { p.Sy = 0.92f; p.Sx = 1.06f; }
                    break;
                case EnemyAnims.Attack:
                    if (frame == 0) { p.Attack = 1; p.Sx = 1.1f; p.Sy = 0.85f; }
                    else { p.Attack = 2; p.Sx = 0.9f; p.Sy = 1.15f; }
                    break;
                case EnemyAnims.Death:
                    p.Dead = true;
                    p.DeathFrame = frame;
                    p.Sx = DeathScale[frame] * 1.1f;
                    p.Sy = DeathScale[frame] * 0.8f;
                    break;
            }
            return p;
        }

        // ------------------------------------------------------------------ thorn_spitter (32 px)

        private static void DrawThornSpitter(PixelCanvas c, Pose p)
        {
            var dark = Rgb(24, 84, 38);
            var mid = Rgb(40, 124, 56);
            var light = Rgb(86, 176, 78);
            var yellow = Rgb(250, 226, 60);
            float cx = c.Width * 0.5f;
            float rx = 9f * p.Sx, ry = 8f * p.Sy;
            float cy = Margin + ry + p.Bob;

            c.FillEllipse(cx, cy, rx, ry, mid);
            c.FillEllipse(cx - 1f, cy - ry * 0.35f, rx * 0.6f, ry * 0.45f, light);
            c.FillEllipse(cx, cy + ry * 0.6f, rx * 0.8f, ry * 0.4f, dark);
            if (p.Dead) { Scatter(c, p, cx, cy, new[] { yellow, mid, dark }); return; }

            int top = Mathf.RoundToInt(cy + ry) - 1;
            int length = p.Attack == 2 ? 5 : p.Attack == 1 ? 2 : 3;
            int[] offsets = { -6, -2, 2, 6 };
            for (int i = 0; i < offsets.Length; i++)
            {
                int x = Mathf.RoundToInt(cx) + offsets[i];
                int height = length + (i % 2);
                for (int k = 0; k < height; k++)
                {
                    Color32 col = k >= height - 2 ? yellow : dark;
                    c.Set(x, top + k, col);
                    if (k == 0) c.Set(x + 1, top + k, dark);
                }
            }

            int ex = Mathf.RoundToInt(cx) + 2, ey = Mathf.RoundToInt(cy) + 1;
            c.FillRect(ex, ey, ex + 1, ey + 1, Rgb(255, 255, 230));
            c.FillRect(ex + 4, ey, ex + 5, ey + 1, Rgb(255, 255, 230));
            c.Set(ex + 1, ey, OutlineColor);
            c.Set(ex + 5, ey, OutlineColor);
            if (p.Attack == 2) c.FillRect(ex + 2, ey - 3, ex + 6, ey - 2, OutlineColor);
        }

        // ------------------------------------------------------------------ bark_brute (48 px)

        private static void DrawBarkBrute(PixelCanvas c, Pose p)
        {
            var dark = Rgb(66, 40, 20);
            var mid = Rgb(104, 68, 34);
            var light = Rgb(146, 102, 56);
            var glow = Rgb(255, 160, 30);
            var dust = Rgb(190, 160, 110);
            int cx = c.Width / 2;
            int height = Mathf.RoundToInt(28f * p.Sy);
            int halfWidth = Mathf.RoundToInt(10f * p.Sx);
            int baseY = Margin + p.Bob;
            int top = baseY + height;

            c.FillRect(cx - halfWidth, baseY, cx + halfWidth, top, mid);
            c.FillEllipse(cx, top, halfWidth, 3.5f, light);
            c.FillEllipse(cx, top, halfWidth * 0.55f, 1.8f, mid);
            for (int x = cx - halfWidth + 2; x < cx + halfWidth; x += 4) c.FillRect(x, baseY, x, top - 2, dark);
            if (p.Dead) { Scatter(c, p, cx, baseY + height * 0.5f, new[] { mid, dark, light }); return; }

            int eyeY = baseY + Mathf.RoundToInt(height * 0.62f);
            c.FillRect(cx + 1, eyeY, cx + 4, eyeY + 1, glow);
            c.FillRect(cx + 7, eyeY, cx + 9, eyeY + 1, glow);

            int shoulder = baseY + Mathf.RoundToInt(height * 0.6f);
            if (p.Attack == 1)
            {
                c.FillRect(cx - halfWidth - 4, shoulder, cx - halfWidth - 1, shoulder + 14, dark);
                c.FillRect(cx + halfWidth + 1, shoulder, cx + halfWidth + 4, shoulder + 14, dark);
            }
            else if (p.Attack == 2)
            {
                c.FillRect(cx - halfWidth - 5, baseY, cx - halfWidth - 1, baseY + 10, dark);
                c.FillRect(cx + halfWidth + 1, baseY, cx + halfWidth + 5, baseY + 10, dark);
                for (int i = 0; i < 4; i++)
                {
                    c.Set(cx - halfWidth - 8 - i * 3, baseY + 1 + (i % 2), dust);
                    c.Set(cx + halfWidth + 8 + i * 3, baseY + 1 + (i % 2), dust);
                }
            }
            else
            {
                c.FillRect(cx - halfWidth - 3, baseY + 6, cx - halfWidth - 1, baseY + 18, dark);
                c.FillRect(cx + halfWidth + 1, baseY + 6, cx + halfWidth + 3, baseY + 18, dark);
            }
        }

        // ------------------------------------------------------------------ spore_mother (40 px)

        private static void DrawSporeMother(PixelCanvas c, Pose p)
        {
            var stem = Rgb(176, 160, 188);
            var stemDark = Rgb(120, 104, 140);
            var cap = Rgb(124, 56, 150);
            var capDark = Rgb(80, 34, 104);
            var spot = Rgb(150, 230, 110);
            int cx = c.Width / 2;
            int baseY = Margin;
            float capCy = baseY + 14 * p.Sy + p.Bob;
            float swell = p.Attack == 1 ? 1.15f : 1f;
            float rx = 15f * p.Sx * swell, ry = 10f * p.Sy * swell;

            c.FillRect(cx - 3, baseY, cx + 3, Mathf.RoundToInt(capCy), stem);
            c.FillRect(cx - 3, baseY, cx - 2, Mathf.RoundToInt(capCy), stemDark);
            c.FillEllipse(cx, capCy, rx, ry, cap);
            c.FillEllipse(cx, capCy - ry * 0.55f, rx * 0.95f, ry * 0.35f, capDark);
            if (p.Dead) { Scatter(c, p, cx, capCy, new[] { cap, spot, capDark }); return; }

            int sx = cx, sy = Mathf.RoundToInt(capCy + ry * 0.4f);
            c.FillEllipse(sx - rx * 0.45f, sy, 2.2f, 1.8f, spot);
            c.FillEllipse(sx + rx * 0.1f, sy + 2f, 2.6f, 2f, spot);
            c.FillEllipse(sx + rx * 0.55f, sy - 1f, 2f, 1.6f, spot);

            int eyeY = baseY + 6;
            c.Set(cx + 1, eyeY, OutlineColor);
            c.Set(cx + 3, eyeY, OutlineColor);
            if (p.Attack == 2)
            {
                int top = Mathf.RoundToInt(capCy + ry);
                for (int i = 0; i < 7; i++) c.Set(cx - 9 + i * 3, Mathf.Min(c.Height - 2, top + 2 + (i * 5) % 6), spot);
            }
        }

        // ------------------------------------------------------------------ sprout_minion (20 px)

        private static void DrawSproutMinion(PixelCanvas c, Pose p)
        {
            var body = Rgb(140, 220, 80);
            var bodyDark = Rgb(92, 170, 56);
            var leaf = Rgb(52, 136, 52);
            float cx = c.Width * 0.5f;
            float rx = 5f * p.Sx, ry = 4f * p.Sy;
            float cy = Margin + ry + p.Bob;

            c.FillEllipse(cx, cy, rx, ry, body);
            c.FillEllipse(cx, cy - ry * 0.45f, rx * 0.85f, ry * 0.4f, bodyDark);
            if (p.Dead) { Scatter(c, p, cx, cy, new[] { body, leaf, bodyDark }); return; }

            int top = Mathf.RoundToInt(cy + ry);
            int ix = Mathf.RoundToInt(cx);
            c.Set(ix - 1, top, leaf); c.Set(ix - 2, top + 1, leaf); c.Set(ix - 3, top + 1, leaf);
            c.Set(ix + 1, top, leaf); c.Set(ix + 2, top + 2, leaf); c.Set(ix + 3, top + 2, leaf);
            c.Set(ix, top, bodyDark);

            int ey = Mathf.RoundToInt(cy) + 1;
            c.Set(ix + 1, ey, OutlineColor);
            c.Set(ix + 3, ey, OutlineColor);
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Deterministic debris around a point: more and further out as the death animation advances.</summary>
        private static void Scatter(PixelCanvas c, Pose p, float cx, float cy, Color32[] palette)
        {
            uint state = 0x9E3779B9u + (uint)p.DeathFrame * 7919u;
            int count = 6 + p.DeathFrame * 3;
            float radius = c.Width * 0.5f * DeathScatter[p.DeathFrame];
            for (int i = 0; i < count; i++)
            {
                state = Next(state);
                float angle = (state & 0xFFFFu) / 65535f * Mathf.PI * 2f;
                state = Next(state);
                float dist = radius * (0.4f + 0.6f * ((state & 0xFFFFu) / 65535f));
                int x = Mathf.RoundToInt(cx + Mathf.Cos(angle) * dist);
                int y = Mathf.RoundToInt(cy + Mathf.Abs(Mathf.Sin(angle)) * dist * 0.8f);
                c.Set(x, y, palette[i % palette.Length]);
            }
        }

        private static uint Next(uint s)
        {
            s ^= s << 13;
            s ^= s >> 17;
            s ^= s << 5;
            return s;
        }

        private static Color32 Rgb(byte r, byte g, byte b) => new Color32(r, g, b, 255);
    }
}
