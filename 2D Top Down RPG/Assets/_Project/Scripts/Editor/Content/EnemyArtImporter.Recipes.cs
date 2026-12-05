using System.Collections.Generic;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>A run of frames out of one sheet: cells are read row-major, trailing empty cells dropped, then Start/Count applied.</summary>
    public sealed class FrameSource
    {
        /// <summary>Path relative to <see cref="EnemyArtRecipes.SourceRoot"/>.</summary>
        public readonly string File;
        public readonly int Start;
        /// <summary>0 = every remaining frame.</summary>
        public readonly int Count;

        public FrameSource(string file, int start = 0, int count = 0)
        {
            File = file;
            Start = start;
            Count = count;
        }
    }

    /// <summary>Where one character's frames come from (New Assets sheets) and how they are post-processed.</summary>
    public sealed class ArtRecipe
    {
        public string Id;
        public int CellW, CellH;
        /// <summary>True: rows are directions (down, left, right, up); s/e/n are read, west is a flip of east. False: single direction, written as "e".</summary>
        public bool FourDir;
        /// <summary>Single-direction source art faces left: mirror it so every character faces right.</summary>
        public bool MirrorSource;
        public int Scale = 1;
        public TintSpec Tint;

        public FrameSource[] Idle, Move, Attack, Telegraph, Hurt, Death, Stun;
        /// <summary>Telegraph = first N attack frames when no explicit telegraph source exists.</summary>
        public int TelegraphFrames = 2;
        public int SyntheticDeathFrames = 5;
    }

    /// <summary>The enemy art recipes (brief 11 / ART_DIRECTION 5) and the direction constants shared with the animator bridge.</summary>
    public static class EnemyArtRecipes
    {
        public const string SourceRoot = "Assets/New Assets";
        public const string South = "s", East = "e", North = "n";

        // Row order of the Monster Pack sheets: down, left, right, up.
        public const int RowSouth = 0, RowEast = 2, RowNorth = 3;

        private const string WolfDir = "Enemy_Single_Winter_Canines/Canines/";
        private const string PackWitch = "Monster_Pack_40/Monster Pack 40 (Skeletons)/Spritesheets/Witch Doctor/";
        private const string GolemArmored = "Enemy_Galore_I/Golem/Armored/";
        private const string GolemBare = "Enemy_Galore_I/Golem/No Armor/";
        private const string SkullDir = "Enemy_Galore_I/Skull/";
        private const string RatDir = "Enemy_Galore_I/Rat/";
        private const string BoarDir = "Monster_Pack_21/Monster Pack 21 (Bovine)/Spritesheets/Updated Boar/";

        private const int GolemHurtFrames = 4;
        private const int SkullAttackFrames = 4;

        private static Dictionary<string, ArtRecipe> _all;

        public const string GrumhalId = "grumhal";

        public static IReadOnlyDictionary<string, ArtRecipe> All => _all ?? (_all = Create());

        public static string[] Directions(ArtRecipe r) => r.FourDir ? new[] { South, East, North } : new[] { East };

        public static int RowOf(string dir)
        {
            switch (dir)
            {
                case South: return RowSouth;
                case North: return RowNorth;
                default: return RowEast;
            }
        }

        private static FrameSource[] One(string file, int start = 0, int count = 0) => new[] { new FrameSource(file, start, count) };

        private static Dictionary<string, ArtRecipe> Create()
        {
            var witchTint = new TintSpec
            {
                Split = 0.6f,
                DarkHue = 0.33f, DarkSaturation = 0.5f, DarkValueMul = 1.7f
            };

            // Grumhal: moss green on light stone, bark brown on dark stone; outline pixels stay as they are.
            var grumhalTint = new TintSpec
            {
                Split = 0.5f,
                DarkHue = 0.07f, DarkSaturation = 0.55f, DarkValueMul = 1.15f,
                LightHue = 0.25f, LightSaturation = 0.45f
            };

            var list = new[]
            {
                new ArtRecipe
                {
                    Id = EnemyCatalog.BlackWolf, CellW = 48, CellH = 32, MirrorSource = true,
                    Idle = One(WolfDir + "Canine_Black_Idle.png"), Move = One(WolfDir + "Canine_Black_Run.png"),
                    Attack = One(WolfDir + "Canine_Black_Attack.png"), Hurt = One(WolfDir + "Canine_Black_Hit.png"),
                    Death = One(WolfDir + "Canine_Black_Death.png")
                },
                new ArtRecipe
                {
                    // No skeleton attack sheet exists (Idle/Move only), so the thrower is a green-tinted Witch Doctor.
                    Id = EnemyCatalog.BoneThrower, CellW = 128, CellH = 128, FourDir = true, Tint = witchTint,
                    Idle = One(PackWitch + "Witch_Doctor_Idle.png"), Move = One(PackWitch + "Witch_Doctor_Move.png"),
                    Attack = One(PackWitch + "Witch_Doctor_Skill.png")
                },
                new ArtRecipe
                {
                    Id = EnemyCatalog.StoneGolem, CellW = 64, CellH = 64,
                    Idle = One(GolemArmored + "Golem_Armor_Idle.png"), Move = One(GolemArmored + "Golem_Armor_Run.png"),
                    Attack = One(GolemArmored + "Golem_Armor_AttackA.png"),
                    Hurt = One(GolemArmored + "Golem_Armor_Hit.png", 0, GolemHurtFrames),
                    Stun = One(GolemArmored + "Golem_Armor_ArmorBreak.png"),
                    Death = new[] { new FrameSource(GolemBare + "Golem_DeathA.png"), new FrameSource(GolemBare + "Golem_DeathB.png") }
                },
                new ArtRecipe
                {
                    // No attack sheet: the telegraph shakes (Hit frames), the "attack" is the first Death frames (the burst), then the real death.
                    Id = EnemyCatalog.FlameSkull, CellW = 64, CellH = 64,
                    Idle = One(SkullDir + "Bones_SingleSkull_Idle.png"), Move = One(SkullDir + "Bones_SingleSkull_Fly.png"),
                    Telegraph = One(SkullDir + "Bones_SingleSkull_Hit.png"),
                    Attack = One(SkullDir + "Bones_SingleSkull_Death.png", 0, SkullAttackFrames),
                    Hurt = One(SkullDir + "Bones_SingleSkull_Hit.png"), Death = One(SkullDir + "Bones_SingleSkull_Death.png")
                },
                new ArtRecipe
                {
                    Id = EnemyCatalog.WitchDoctor, CellW = 128, CellH = 128, FourDir = true,
                    Idle = One(PackWitch + "Witch_Doctor_Idle.png"), Move = One(PackWitch + "Witch_Doctor_Move.png"),
                    Attack = One(PackWitch + "Witch_Doctor_Skill.png")
                },
                new ArtRecipe
                {
                    Id = EnemyCatalog.Rat, CellW = 64, CellH = 64,
                    Idle = One(RatDir + "Rat_Idle.png"), Move = One(RatDir + "Rat_Run.png"), Attack = One(RatDir + "Rat_Attack.png"),
                    Hurt = One(RatDir + "Rat_Hit.png"), Death = One(RatDir + "Rat_Death.png")
                },
                new ArtRecipe
                {
                    // Attack sheet: frame 0 wind-up, frame 1 charge arrow, 2-3 dust, 4-5 recover. No hurt/death sheets: derived.
                    Id = EnemyCatalog.Boar, CellW = 128, CellH = 128, FourDir = true,
                    Idle = One(BoarDir + "Boar_Idle.png"), Move = One(BoarDir + "Boar_Move.png"), Attack = One(BoarDir + "Boar_Attack.png")
                },
                new ArtRecipe
                {
                    // Temporary Grumhal: armored golem x2, moss/bark tint (single direction, frames go to Art/Bosses/Grumhal/Frames).
                    Id = GrumhalId, CellW = 64, CellH = 64, Scale = 2, Tint = grumhalTint,
                    Idle = One(GolemArmored + "Golem_Armor_Idle.png"),
                    Attack = One(GolemArmored + "Golem_Armor_AttackA.png"),
                    Hurt = One(GolemArmored + "Golem_Armor_Hit.png", 0, GolemHurtFrames),
                    Death = new[] { new FrameSource(GolemBare + "Golem_DeathA.png"), new FrameSource(GolemBare + "Golem_DeathB.png") }
                }
            };

            var map = new Dictionary<string, ArtRecipe>();
            foreach (ArtRecipe r in list) map[r.Id] = r;
            return map;
        }
    }
}
