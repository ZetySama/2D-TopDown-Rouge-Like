using System;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Pure naming and animation-table helpers for the hero art pipeline.</summary>
    public static class ArtNaming
    {
        /// <summary>Animation definition: name, playback fps, loop flag and available directions.</summary>
        public readonly struct AnimDef
        {
            public readonly string Name;
            public readonly int Fps;
            public readonly bool Loop;
            public readonly string[] Directions;

            public AnimDef(string name, int fps, bool loop, params string[] directions)
            {
                Name = name; Fps = fps; Loop = loop; Directions = directions;
            }
        }

        /// <summary>Source direction names of the 8 rotation images.</summary>
        public static readonly string[] RotationDirections =
            { "south", "south-east", "east", "north-east", "north", "north-west", "west", "south-west" };

        private static readonly string[] ThreeDirs = { "south", "east", "north" };
        private static readonly string[] SouthOnly = { "south" };

        /// <summary>All hero animations (contract: state names are "&lt;anim&gt;_&lt;s|e|n&gt;").</summary>
        public static readonly AnimDef[] HeroAnimations =
        {
            new AnimDef("idle", 6, true, ThreeDirs),
            new AnimDef("run", 12, true, ThreeDirs),
            new AnimDef("dash", 16, false, ThreeDirs),
            new AnimDef("hurt", 12, false, ThreeDirs),
            new AnimDef("death", 10, false, SouthOnly),
        };

        /// <summary>Maps south/east/north (or already short s/e/n) to s/e/n.</summary>
        public static string DirectionShort(string direction)
        {
            if (string.IsNullOrEmpty(direction)) throw new ArgumentException("Direction is empty.", nameof(direction));
            switch (direction.ToLowerInvariant())
            {
                case "south": case "s": return "s";
                case "east": case "e": return "e";
                case "north": case "n": return "n";
                default: throw new ArgumentException("Unsupported direction: " + direction, nameof(direction));
            }
        }

        /// <summary>"hero_run_e_03.png".</summary>
        public static string FrameFileName(string anim, string direction, int index)
        {
            return "hero_" + anim + "_" + DirectionShort(direction) + "_" + index.ToString("00") + ".png";
        }

        /// <summary>"hero_run_e" (animation clip asset name).</summary>
        public static string ClipName(string anim, string direction)
        {
            return "hero_" + anim + "_" + DirectionShort(direction);
        }

        /// <summary>"run_e" (animator state name).</summary>
        public static string StateName(string anim, string direction)
        {
            return anim + "_" + DirectionShort(direction);
        }

        /// <summary>"hero_rot_north-east.png".</summary>
        public static string RotationFileName(string direction)
        {
            return "hero_rot_" + direction + ".png";
        }

        /// <summary>Parses "frame_007.png" to 7. Returns -1 when the name does not match.</summary>
        public static int ParseFrameIndex(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return -1;
            string n = System.IO.Path.GetFileNameWithoutExtension(fileName);
            const string prefix = "frame_";
            if (!n.StartsWith(prefix, StringComparison.Ordinal)) return -1;
            return int.TryParse(n.Substring(prefix.Length), out int v) ? v : -1;
        }
    }
}
