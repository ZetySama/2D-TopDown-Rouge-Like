using System.Collections.Generic;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Which IEnemyAttack component an enemy prefab gets.</summary>
    public enum EnemyAttackKind { Lunge, Projectile, Slam, Explode, Summon }

    /// <summary>
    /// Editor-only description of one enemy: GDD 8.1 stats (written into EnemyDefinition) plus prefab/art parameters.
    /// Plain data so the content builders stay free of magic numbers.
    /// </summary>
    public sealed class EnemySpec
    {
        public string Id;
        public EnemyAttackKind Attack;

        // Definition values.
        public float MaxHealth = 60f;
        public float MoveSpeed = 3f;
        public float KnockbackResistance;
        public float DetectionRange = 12f;
        public float PreferredRange = 1.2f;
        public float RetreatRangeRatio;
        public float AttackRange = 4.5f;
        public float AttackDamage = 12f;
        public float TelegraphTime = 0.5f;
        public float ActiveTime = 0.25f;
        public float RecoverTime = 0.8f;
        public float AttackCooldown = 0.5f;
        public float AttackKnockback;
        public float AreaRadius;
        public Color TelegraphColor = new Color(1f, 0.25f, 0.2f, 0.8f);
        public float LungeDistance = 5f;
        public float LungeSpeed = 20f;
        public float ProjectileSpeed = 8f;
        public float ProjectileLifetime = 3f;
        public float DeathExplosionDelay = 0.4f;
        public int SummonCount = 2;
        public int SummonMaxAlive = 4;
        public float Poise;
        public int GoldMin;
        public int GoldMax;

        // Collider, hurtbox and shadow sizes are computed from the imported (cropped) sprite by EnemyContentBuilder.

        /// <summary>Art recipe (source sheets) of this enemy.</summary>
        public ArtRecipe Recipe => EnemyArtRecipes.All.TryGetValue(Id, out ArtRecipe r) ? r : null;

        /// <summary>PascalCase form of the id (black_wolf -> BlackWolf), used for folders, controllers, assets and prefabs.</summary>
        public string Pascal => EnemyCatalog.ToPascal(Id);

        public string DefinitionPath => EnemyCatalog.DataDir + "/Enemy_" + Pascal + ".asset";
        public string PrefabPath => EnemyCatalog.PrefabDir + "/Enemy_" + Pascal + ".prefab";
        public string ArtDir => EnemyCatalog.ArtRoot + "/" + Pascal;
        public string FramesDir => ArtDir + "/Frames";
        public string AnimDir => ArtDir + "/Anim";
        public string ControllerPath => AnimDir + "/" + Pascal + ".controller";
        public string ClipPath(string anim, string dir) => AnimDir + "/" + Id + "_" + anim + "_" + dir + ".anim";
        public string FramePath(string anim, string dir, int index) => FramesDir + "/" + Id + "_" + anim + "_" + dir + "_" + index.ToString("00") + ".png";
    }

    /// <summary>
    /// Animation names and frame rates shared by the importer and builder. Controller states are "&lt;anim&gt;_&lt;dir&gt;" (dir s/e/n);
    /// these names are the EnemyAnimatorBridge contract. Stun (golem ArmorBreak) is optional.
    /// </summary>
    public static class EnemyAnims
    {
        public const string Idle = "idle", Move = "move", Telegraph = "telegraph", Attack = "attack", Hurt = "hurt", Death = "death", Stun = "stun";
        public static readonly string[] All = { Idle, Move, Telegraph, Attack, Hurt, Death };

        public static float Fps(string anim)
        {
            switch (anim)
            {
                case Idle: return 6f;
                case Move: return 10f;
                case Telegraph: return 6f;
                case Attack: return 12f;
                case Hurt: return 10f;
                case Death: return 10f;
                case Stun: return 10f;
                default: return 10f;
            }
        }

        public static bool Loops(string anim) => anim == Idle || anim == Move || anim == Telegraph;
    }

    /// <summary>The Region 1 roster (GDD 8.1, ART_DIRECTION 5) and shared asset paths.</summary>
    public static class EnemyCatalog
    {
        public const string ProjectRoot = "Assets/_Project";
        public const string ArtRoot = ProjectRoot + "/Art/Enemies";
        public const string DataDir = ProjectRoot + "/Data/Enemies";
        public const string PrefabDir = ProjectRoot + "/Prefabs/Enemies";
        public const string SharedPrefabDir = PrefabDir + "/Shared";
        public const string VfxPrefabDir = ProjectRoot + "/Prefabs/VFX";
        public const string VfxArtDir = ProjectRoot + "/Art/VFX";

        public const string BlackWolf = "black_wolf";
        public const string BoneThrower = "bone_thrower";
        public const string StoneGolem = "stone_golem";
        public const string FlameSkull = "flame_skull";
        public const string WitchDoctor = "witch_doctor";
        public const string Rat = "rat";
        public const string Boar = "boar";

        // Retired ids (old placeholder / PixelLab roster). No longer in All; kept so code not yet migrated still compiles.
        public const string MossSlime = "moss_slime";
        public const string ThornSpitter = "thorn_spitter";
        public const string BarkBrute = "bark_brute";
        public const string BoomShroom = "boom_shroom";
        public const string SporeMother = "spore_mother";
        public const string SproutMinion = "sprout_minion";

        private static List<EnemySpec> _all;

        /// <summary>All enemies, minions first so prefabs that reference them can be built in order.</summary>
        public static IReadOnlyList<EnemySpec> All => _all ?? (_all = Create());

        public static EnemySpec Get(string id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Id == id) return All[i];
            return null;
        }

        /// <summary>black_wolf -> BlackWolf.</summary>
        public static string ToPascal(string id)
        {
            if (string.IsNullOrEmpty(id)) return id;
            var sb = new System.Text.StringBuilder(id.Length);
            bool upper = true;
            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                if (c == '_') { upper = true; continue; }
                sb.Append(upper ? char.ToUpperInvariant(c) : c);
                upper = false;
            }
            return sb.ToString();
        }

        private static List<EnemySpec> Create()
        {
            return new List<EnemySpec>
            {
                // Minion (Spore Mother's sprout values).
                new EnemySpec
                {
                    Id = Rat, Attack = EnemyAttackKind.Lunge,
                    MaxHealth = 15f, MoveSpeed = 4f, DetectionRange = 14f, PreferredRange = 0.8f, AttackRange = 3f,
                    AttackDamage = 6f, TelegraphTime = 0.5f, ActiveTime = 0.2f, RecoverTime = 0.6f, AttackCooldown = 0.8f,
                    AttackKnockback = 1f, LungeDistance = 3f, LungeSpeed = 14f, TelegraphColor = new Color(0.9f, 0.55f, 0.35f, 0.8f)
                },
                // Melee runner (Balcik Atilgan values).
                new EnemySpec
                {
                    Id = BlackWolf, Attack = EnemyAttackKind.Lunge,
                    MaxHealth = 60f, MoveSpeed = 3f, AttackRange = 4.5f, AttackDamage = 12f, TelegraphTime = 0.5f,
                    ActiveTime = 0.25f, RecoverTime = 0.8f, AttackCooldown = 0.5f, AttackKnockback = 1.5f,
                    LungeDistance = 5f, LungeSpeed = 20f, TelegraphColor = new Color(1f, 0.3f, 0.25f, 0.8f),
                    GoldMin = 2, GoldMax = 3
                },
                // Ranged (Dikenli Nisanci values).
                new EnemySpec
                {
                    Id = BoneThrower, Attack = EnemyAttackKind.Projectile,
                    MaxHealth = 40f, MoveSpeed = 2.5f, PreferredRange = 6f, RetreatRangeRatio = 0.7f, AttackRange = 9f,
                    AttackDamage = 10f, TelegraphTime = 0.6f, ActiveTime = 0.1f, RecoverTime = 0.4f, AttackCooldown = 2f,
                    AttackKnockback = 0.5f, ProjectileSpeed = 8f, ProjectileLifetime = 3f,
                    TelegraphColor = new Color(0.95f, 1f, 0.6f, 0.8f), GoldMin = 1, GoldMax = 1
                },
                // Tank / poise (Kabuk Bekcisi values).
                new EnemySpec
                {
                    Id = StoneGolem, Attack = EnemyAttackKind.Slam,
                    MaxHealth = 160f, MoveSpeed = 2f, KnockbackResistance = 0.6f, PreferredRange = 1.2f, AttackRange = 1.7f,
                    AttackDamage = 18f, TelegraphTime = 0.8f, ActiveTime = 0.15f, RecoverTime = 1.2f, AttackCooldown = 0.8f,
                    AttackKnockback = 2f, AreaRadius = 1.8f, Poise = 60f, TelegraphColor = new Color(1f, 0.55f, 0.15f, 0.8f),
                    GoldMin = 6, GoldMax = 6
                },
                // Explosive (Mantar Bombasi values).
                new EnemySpec
                {
                    Id = FlameSkull, Attack = EnemyAttackKind.Explode,
                    MaxHealth = 30f, MoveSpeed = 4.5f, PreferredRange = 1f, AttackRange = 2.5f, AttackDamage = 25f,
                    TelegraphTime = 0.9f, ActiveTime = 0.1f, RecoverTime = 0.1f, AttackCooldown = 0.5f, AttackKnockback = 3f,
                    AreaRadius = 3f, DeathExplosionDelay = 0.4f, TelegraphColor = new Color(1f, 0.2f, 0.15f, 0.8f)
                },
                // Summoner (Spor Ana values); summons rats.
                new EnemySpec
                {
                    Id = WitchDoctor, Attack = EnemyAttackKind.Summon,
                    MaxHealth = 70f, MoveSpeed = 2.2f, DetectionRange = 14f, PreferredRange = 6f, RetreatRangeRatio = 0.8f,
                    AttackRange = 8f, AttackDamage = 6f, TelegraphTime = 1f, ActiveTime = 0.2f, RecoverTime = 0.8f,
                    AttackCooldown = 6f, AreaRadius = 2f, SummonCount = 2, SummonMaxAlive = 4,
                    TelegraphColor = new Color(0.4f, 1f, 0.4f, 0.8f), GoldMin = 8, GoldMax = 8
                },
                // Elite charger: long lunge, heavy hit.
                new EnemySpec
                {
                    Id = Boar, Attack = EnemyAttackKind.Lunge,
                    MaxHealth = 120f, MoveSpeed = 3.5f, KnockbackResistance = 0.3f, DetectionRange = 14f, PreferredRange = 1f,
                    AttackRange = 9f, AttackDamage = 20f, TelegraphTime = 0.7f, ActiveTime = 0.35f, RecoverTime = 1.2f,
                    AttackCooldown = 0.8f, AttackKnockback = 3f, LungeDistance = 7f, LungeSpeed = 22f,
                    TelegraphColor = new Color(1f, 0.85f, 0.1f, 0.85f), GoldMin = 5, GoldMax = 5
                }
            };
        }
    }
}
