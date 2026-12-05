using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Prefab part of <see cref="BossContentBuilder"/>: Boss_Grumhal prefab and the Boss room wiring.</summary>
    public static partial class BossContentBuilder
    {
        private const string LitMatPath = Root + "/Art/Materials/mat_sprite_lit_flash.mat";
        private const string ShadowPath = Root + "/Art/Characters/shadow_blob.png";
        private const string RingPrefabPath = EnemyCatalog.SharedPrefabDir + "/TelegraphRing.prefab";
        private const string LinePrefabPath = EnemyCatalog.SharedPrefabDir + "/TelegraphLine.prefab";
        private const string ProjectilePrefabPath = EnemyCatalog.SharedPrefabDir + "/EnemyProjectile.prefab";
        private const string SlamVfxPath = EnemyCatalog.VfxPrefabDir + "/Vfx_Slam.prefab";
        private const string ExplosionVfxPath = EnemyCatalog.VfxPrefabDir + "/Vfx_Explosion.prefab";
        private const string DeathVfxPath = EnemyCatalog.VfxPrefabDir + "/Vfx_EnemyDeathBurst.prefab";
        private const string SummonVfxPath = EnemyCatalog.VfxPrefabDir + "/Vfx_Summon.prefab";
        private const string BossRoomPath = Root + "/Prefabs/Rooms/Forest/Room_Forest_Boss.prefab";

        // Fallbacks when the idle frame cannot be measured; normally sizes come from the cropped art (see MeasureBoss).
        private const float BodyRadius = 1.2f;
        private const float BodyCenterY = 1.2f;
        private const float HurtRadius = 1.9f;
        private const float HurtCenterY = 1.6f;
        private const float ShadowScale = 4.5f;

        private const float BodyRadiusFactor = 0.5f;
        private const float HurtRadiusFactor = 0.4f;
        private const float ShadowWidthFactor = 0.8f;
        private const float BossShadowSpriteWidth = 1f;
        private const float BossHealthMax = 2800f;
        private const float BossSpawnY = 2.5f;

        private static T LoadComponent<T>(string path) where T : Component
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            T c = go != null ? go.GetComponent<T>() : null;
            if (c == null) ContentUtil.Fail("Missing prefab (run Tools/Setup/Build Enemy Content first): " + path);
            return c;
        }

        private struct BossShape
        {
            public float BodyRadius, BodyCenterY, HurtRadius, HurtCenterY, ShadowScale;
        }

        /// <summary>Collider and shadow sizes from the tight bounds of the first idle frame.</summary>
        private static BossShape MeasureBoss()
        {
            var fallback = new BossShape { BodyRadius = BodyRadius, BodyCenterY = BodyCenterY, HurtRadius = HurtRadius, HurtCenterY = HurtCenterY, ShadowScale = ShadowScale };
            if (!EnemyArtImporter.TryGetBounds(FramePath("idle", 0), out RectInt b, out int cw, out int ch)) return fallback;

            const float ppu = PixelArtImportPostprocessor.PixelsPerUnit;
            float w = b.width / ppu, h = b.height / ppu, floor = b.y / ppu;
            float radius = BodyRadiusFactor * Mathf.Min(w, h);
            var shadow = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowPath);
            float shadowWidth = shadow != null ? shadow.bounds.size.x : BossShadowSpriteWidth;
            return new BossShape
            {
                BodyRadius = radius,
                BodyCenterY = floor + radius,
                HurtRadius = Mathf.Max(radius, HurtRadiusFactor * Mathf.Max(w, h)),
                HurtCenterY = floor + h * 0.5f,
                ShadowScale = w * ShadowWidthFactor / shadowWidth
            };
        }

        private static BossBrain BuildBossPrefab(BossDefinition def, Sprite idleSprite)
        {
            BossShape shape = MeasureBoss();
            var lit = AssetDatabase.LoadAssetAtPath<Material>(LitMatPath);
            var ring = LoadComponent<TelegraphView>(RingPrefabPath);
            var line = LoadComponent<TelegraphView>(LinePrefabPath);
            var projectile = LoadComponent<EnemyProjectile>(ProjectilePrefabPath);
            var slamVfx = LoadComponent<PooledVfx>(SlamVfxPath);
            var explosionVfx = LoadComponent<PooledVfx>(ExplosionVfxPath);
            var deathVfx = LoadComponent<PooledVfx>(DeathVfxPath);
            var summonVfx = LoadComponent<PooledVfx>(SummonVfxPath);
            EnemyBrain minion = LoadComponent<EnemyBrain>(EnemyCatalog.PrefabDir + "/Enemy_Rat.prefab");
            var minionDef = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyCatalog.DataDir + "/Enemy_Rat.asset");
            if (minionDef == null) ContentUtil.Fail("Enemy_Rat definition missing (run Build Enemy Content).");

            var root = new GameObject("Boss_Grumhal") { layer = GameLayers.Enemy };
            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.linearDamping = 0f;
            rb.mass = 50f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var body = root.AddComponent<CircleCollider2D>();
            body.radius = shape.BodyRadius;
            body.offset = new Vector2(0f, shape.BodyCenterY);

            var health = root.AddComponent<Health>();
            ContentUtil.Set(health, "_team", Team.Enemy);
            ContentUtil.Set(health, "_maxHealth", BossHealthMax);

            var group = root.AddComponent<SortingGroup>();
            group.sortingLayerName = SortingLayers.Entities;

            var visual = new GameObject("Visual") { layer = GameLayers.Enemy };
            visual.transform.SetParent(root.transform, false);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = idleSprite;
            if (lit != null) sr.sharedMaterial = lit;
            ContentUtil.SetSorting(sr, SortingLayers.Entities, 0);
            var animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            if (animator.runtimeAnimatorController == null) ContentUtil.Fail("Animator controller missing: " + ControllerPath);
            var flash = visual.AddComponent<SpriteFlash>();
            ContentUtil.Set(flash, "_renderers", new Object[] { sr });

            var shadow = new GameObject("Shadow") { layer = GameLayers.Enemy };
            shadow.transform.SetParent(root.transform, false);
            shadow.transform.localScale = new Vector3(shape.ShadowScale, shape.ShadowScale, 1f);
            var shadowSr = shadow.AddComponent<SpriteRenderer>();
            shadowSr.sprite = ContentUtil.LoadSprite(ShadowPath);
            ContentUtil.SetSorting(shadowSr, SortingLayers.Shadows, 0);

            var hurt = new GameObject("Hurtbox") { layer = GameLayers.EnemyHurtbox };
            hurt.transform.SetParent(root.transform, false);
            var hurtCol = hurt.AddComponent<CircleCollider2D>();
            hurtCol.isTrigger = true;
            hurtCol.radius = shape.HurtRadius;
            hurtCol.offset = new Vector2(0f, shape.HurtCenterY);
            var hurtbox = hurt.AddComponent<Hurtbox>();
            ContentUtil.Set(hurtbox, "_owner", health);

            root.AddComponent<StatusEffectHost>();

            var emitter = root.AddComponent<TelegraphEmitter>();
            ContentUtil.Set(emitter, "_ringPrefab", ring);
            ContentUtil.Set(emitter, "_linePrefab", line);
            ContentUtil.Set(emitter, "_flash", flash);
            ContentUtil.Set(emitter, "_sprite", sr);

            // Attacks (timings per GDD 9.1).
            var root1 = root.AddComponent<RootEruptionAttack>();
            SetAttackBase(root1, 0.8f, 1.4f, new Color(0.45f, 0.75f, 0.25f, 0.85f));
            ContentUtil.Set(root1, "_ringPrefab", ring);
            ContentUtil.Set(root1, "_eruptionVfx", slamVfx);

            var slam = root.AddComponent<BarkSlamAttack>();
            SetAttackBase(slam, 0.8f, 1.2f, new Color(0.6f, 0.38f, 0.16f, 0.85f));
            ContentUtil.Set(slam, "_slamVfx", slamVfx);

            var thorns = root.AddComponent<ThornVolleyAttack>();
            SetAttackBase(thorns, 0.6f, 1f, new Color(0.9f, 0.85f, 0.3f, 0.8f));
            ContentUtil.Set(thorns, "_projectilePrefab", projectile);

            var summon = root.AddComponent<SummonSaplingsAttack>();
            SetAttackBase(summon, 1f, 1.2f, new Color(0.35f, 0.9f, 0.35f, 0.85f));
            ContentUtil.Set(summon, "_minionPrefab", minion);
            ContentUtil.Set(summon, "_minionDefinition", minionDef);
            ContentUtil.Set(summon, "_summonVfx", summonVfx);

            var charge = root.AddComponent<ChargeAttack>();
            SetAttackBase(charge, 1.2f, 0.8f, new Color(1f, 0.2f, 0.15f, 0.85f));
            ContentUtil.Set(charge, "_impactVfx", explosionVfx);

            var brain = root.AddComponent<BossBrain>();
            ContentUtil.Set(brain, "_definition", def);
            ContentUtil.Set(brain, "_body", rb);
            ContentUtil.Set(brain, "_health", health);
            ContentUtil.Set(brain, "_telegraph", emitter);
            ContentUtil.Set(brain, "_animator", animator);
            ContentUtil.Set(brain, "_sprite", sr);
            ContentUtil.Set(brain, "_flash", flash);
            ContentUtil.Set(brain, "_artFacesRight", true);

            var bridge = root.AddComponent<BossHealthBridge>();
            ContentUtil.Set(bridge, "_brain", brain);
            ContentUtil.Set(bridge, "_health", health);
            ContentUtil.Set(bridge, "_flash", flash);
            ContentUtil.Set(bridge, "_deathVfx", deathVfx);
            ContentUtil.Set(bridge, "_collidersToDisable", new Object[] { body, hurtCol });

            GameObject prefab = ContentUtil.SavePrefab(root, BossPrefabPath);
            return prefab != null ? prefab.GetComponent<BossBrain>() : null;
        }

        private static void SetAttackBase(Component attack, float telegraph, float recover, Color color)
        {
            ContentUtil.Set(attack, "_telegraphTime", telegraph);
            ContentUtil.Set(attack, "_recoverTime", recover);
            ContentUtil.Set(attack, "_telegraphColor", color);
        }

        // ------------------------------------------------------------------ boss room

        private static void WireBossRoom(BossDefinition def, BossBrain bossPrefab)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(BossRoomPath) == null)
            {
                ContentUtil.Fail("Boss room prefab missing (run the forest rooms builder first): " + BossRoomPath);
                return;
            }

            GameObject room = PrefabUtility.LoadPrefabContents(BossRoomPath);
            try
            {
                var controller = room.GetComponent<RoomController>();
                if (controller == null) { ContentUtil.Fail("Boss room has no RoomController."); return; }

                Transform encounterT = room.transform.Find("BossEncounter");
                if (encounterT == null)
                {
                    encounterT = new GameObject("BossEncounter").transform;
                    encounterT.SetParent(room.transform, false);
                }
                Transform spawn = encounterT.Find("BossSpawn");
                if (spawn == null)
                {
                    spawn = new GameObject("BossSpawn").transform;
                    spawn.SetParent(encounterT, false);
                }
                spawn.position = new Vector3(0f, BossSpawnY, 0f);

                Transform enemies = room.transform.Find("Enemies");
                if (enemies == null)
                {
                    enemies = new GameObject("Enemies").transform;
                    enemies.SetParent(room.transform, false);
                }

                var encounter = GetOrAdd<BossEncounter>(encounterT.gameObject);
                var player = GetOrAdd<DialoguePlayer>(encounterT.gameObject);
                var intro = GetOrAdd<BossIntroDirector>(encounterT.gameObject);
                var arena = GetOrAdd<BossArena>(encounterT.gameObject);
                var audio = GetOrAdd<AudioSource>(encounterT.gameObject);
                audio.playOnAwake = false;
                audio.loop = false;
                audio.spatialBlend = 0f;
                ContentUtil.Set(player, "_voiceSource", audio);

                Light2D light = null;
                foreach (Light2D candidate in room.GetComponentsInChildren<Light2D>(true))
                    if (candidate.lightType == Light2D.LightType.Global) { light = candidate; break; }
                ContentUtil.Set(arena, "_arenaLight", light);
                WriteArenaSteps(arena);

                ContentUtil.Set(encounter, "_definition", def);
                ContentUtil.Set(encounter, "_bossPrefab", bossPrefab);
                ContentUtil.Set(encounter, "_spawnPoint", spawn);
                ContentUtil.Set(encounter, "_enemyParent", enemies);
                ContentUtil.Set(encounter, "_dialogue", player);
                ContentUtil.Set(encounter, "_intro", intro);
                ContentUtil.Set(encounter, "_arena", arena);
                ContentUtil.Set(controller, "_bossEncounter", encounter);

                PrefabUtility.SaveAsPrefabAsset(room, BossRoomPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(room);
            }
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        private static void WriteArenaSteps(BossArena arena)
        {
            var colors = new[] { new Color(0.75f, 0.95f, 0.7f), new Color(0.55f, 0.5f, 0.45f), new Color(1f, 0.4f, 0.3f) };
            var intensities = new[] { 1f, 0.8f, 0.9f };
            var so = new SerializedObject(arena);
            SerializedProperty steps = so.FindProperty("_steps");
            steps.arraySize = colors.Length;
            for (int i = 0; i < colors.Length; i++)
            {
                SerializedProperty step = steps.GetArrayElementAtIndex(i);
                step.FindPropertyRelative("LightColor").colorValue = colors[i];
                step.FindPropertyRelative("LightIntensity").floatValue = intensities[i];
                step.FindPropertyRelative("TweenSeconds").floatValue = i == 0 ? 0.1f : 1.5f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
