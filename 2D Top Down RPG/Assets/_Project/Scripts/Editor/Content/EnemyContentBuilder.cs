using System;
using System.Collections.Generic;
using System.IO;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Idempotent builder for the Phase 2 enemy content: EnemyDefinition assets (GDD 8.1), pooled telegraph/projectile/VFX
    /// prefabs, one prefab per enemy and the Test_Waves scene (see EnemyContentBuilder.Scene.cs). All wiring goes through
    /// SerializedObject on private field names; problems are logged with Debug.LogError and counted.
    /// </summary>
    public static partial class EnemyContentBuilder
    {
        private const string LogTag = "[EnemyContent] ";

        private const string LitMatPath = EnemyCatalog.ProjectRoot + "/Art/Materials/mat_sprite_lit_flash.mat";
        private const string UnlitMatPath = EnemyCatalog.ProjectRoot + "/Art/Materials/mat_sprite_unlit_flash.mat";
        private const string ParticleMatPath = EnemyCatalog.ProjectRoot + "/Art/Materials/mat_vfx_particle.mat";
        private const string ShadowPath = EnemyCatalog.ProjectRoot + "/Art/Characters/shadow_blob.png";

        private const string RingSpritePath = EnemyCatalog.VfxArtDir + "/vfx_telegraph_ring.png";
        private const string PixelSpritePath = EnemyCatalog.VfxArtDir + "/vfx_pixel_1x1.png";
        private const string ThornSpritePath = EnemyCatalog.VfxArtDir + "/vfx_thorn_projectile.png";

        private const string RingPrefabPath = EnemyCatalog.SharedPrefabDir + "/TelegraphRing.prefab";
        private const string LinePrefabPath = EnemyCatalog.SharedPrefabDir + "/TelegraphLine.prefab";
        private const string ProjectilePrefabPath = EnemyCatalog.SharedPrefabDir + "/EnemyProjectile.prefab";
        private const string DeathBurstPath = EnemyCatalog.VfxPrefabDir + "/Vfx_EnemyDeathBurst.prefab";
        private const string ExplosionPath = EnemyCatalog.VfxPrefabDir + "/Vfx_Explosion.prefab";
        private const string ThornImpactPath = EnemyCatalog.VfxPrefabDir + "/Vfx_ThornImpact.prefab";
        private const string SlamPath = EnemyCatalog.VfxPrefabDir + "/Vfx_Slam.prefab";
        private const string SummonPath = EnemyCatalog.VfxPrefabDir + "/Vfx_Summon.prefab";

        private const int RingTextureSize = 32;
        private const int ThornTextureSize = 8;
        private const float RingOuterRadius = 15.5f;
        private const float RingInnerRadius = 13f;
        private const float RingFillAlpha = 0.16f;
        private const float ProjectileRadius = 0.15f;
        private const float HurtboxMinRadius = 0.2f;
        private const float DefaultLungeLineWidth = 0.5f;

        // Collider / shadow sizing from the cropped idle sprite (units).
        private const float BodyMinRadius = 0.2f;
        private const float BodyRadiusFactor = 0.5f;
        private const float HurtboxPadding = 0.1f;
        private const float HurtboxFactor = 0.4f;
        private const float ShadowWidthFactor = 0.8f;
        private const float ShadowMinScale = 0.5f;
        private const float HitRadiusPadding = 0.15f;
        private const float HitRadiusMin = 0.4f;

        /// <summary>Prefab/material assets shared by every enemy.</summary>
        private sealed class Shared
        {
            public Material Lit, Unlit, Particle;
            public TelegraphView Ring, Line;
            public EnemyProjectile Projectile;
            public PooledVfx DeathBurst, Explosion, ThornImpact, Slam, Summon;
        }

        [MenuItem("Tools/Setup/Build Enemy Content")]
        public static void Build() => Run(false);

        [MenuItem("Tools/Setup/Build Enemy Content (Reset Definition Values)")]
        public static void BuildResetDefinitions() => Run(true);

        private static void Run(bool resetDefinitions)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError(LogTag + "Exit Play Mode first.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            ContentUtil.ResetErrors();
            try
            {
                if (!EnemyArtImporter.AllFramesPresent()) EnemyArtImporter.ImportAll();

                Shared shared = BuildShared();
                var definitions = new Dictionary<string, EnemyDefinition>();
                foreach (EnemySpec spec in EnemyCatalog.All) definitions[spec.Id] = EnsureDefinition(spec, resetDefinitions);
                AssetDatabase.SaveAssets();

                var brains = new Dictionary<string, EnemyBrain>();
                foreach (EnemySpec spec in EnemyCatalog.All)
                    brains[spec.Id] = BuildEnemyPrefab(spec, definitions[spec.Id], shared, brains, definitions);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                BuildWavesScene();

                AssetDatabase.SaveAssets();
                if (ContentUtil.Errors == 0) Debug.Log(LogTag + "Enemy content built: " + EnemyCatalog.All.Count + " definitions, " + EnemyCatalog.All.Count + " prefabs, shared prefabs, " + WavesScenePath);
                else Debug.LogWarning(LogTag + "Finished with " + ContentUtil.Errors + " problem(s). See errors above.");
            }
            catch (Exception e)
            {
                Debug.LogError(LogTag + "Build failed: " + e);
            }
        }

        // ------------------------------------------------------------------ shared assets

        private static Shared BuildShared()
        {
            var shared = new Shared
            {
                Lit = EnsureMaterial(LitMatPath, "EmberWick/Sprite-Lit-Flash"),
                Unlit = EnsureMaterial(UnlitMatPath, "EmberWick/Sprite-Unlit-Flash"),
                Particle = EnsureMaterial(ParticleMatPath, "Sprites/Default")
            };

            EnsureGeneratedSprite(RingSpritePath, RingTextureSize, RingTextureSize, DrawRing);
            EnsureGeneratedSprite(PixelSpritePath, 1, 1, (px, w, h) => px[0] = new Color32(255, 255, 255, 255));
            EnsureGeneratedSprite(ThornSpritePath, ThornTextureSize, ThornTextureSize, DrawThorn);

            shared.Ring = BuildTelegraphPrefab(RingPrefabPath, RingSpritePath, shared.Unlit);
            shared.Line = BuildTelegraphPrefab(LinePrefabPath, PixelSpritePath, shared.Unlit);
            shared.DeathBurst = BuildParticleVfx(DeathBurstPath, shared.Particle, new Color(0.45f, 0.85f, 0.35f), new Color(0.15f, 0.45f, 0.2f), 14, 3.5f, 0.2f, 0.6f, 0.3f);
            shared.Explosion = BuildParticleVfx(ExplosionPath, shared.Particle, new Color(1f, 0.55f, 0.1f), new Color(1f, 0.9f, 0.3f), 40, 7f, 0.3f, 0.5f, 1.2f);
            shared.ThornImpact = BuildParticleVfx(ThornImpactPath, shared.Particle, new Color(0.95f, 0.9f, 0.3f), new Color(0.2f, 0.5f, 0.2f), 6, 2.5f, 0.12f, 0.3f, 0.1f);
            shared.Slam = BuildParticleVfx(SlamPath, shared.Particle, new Color(0.75f, 0.62f, 0.42f), new Color(0.45f, 0.3f, 0.16f), 24, 5f, 0.22f, 0.5f, 1.4f);
            shared.Summon = BuildParticleVfx(SummonPath, shared.Particle, new Color(0.55f, 1f, 0.45f), new Color(0.75f, 0.45f, 0.9f), 16, 2.5f, 0.16f, 0.7f, 0.8f);
            shared.Projectile = BuildProjectilePrefab(shared);
            return shared;
        }

        private static Material EnsureMaterial(string path, string shaderName)
        {
            ContentUtil.EnsureFolder(Path.GetDirectoryName(path));
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            Shader shader = Shader.Find(shaderName);
            if (shader == null) { ContentUtil.Fail("Shader not found: " + shaderName); return null; }
            mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>Writes a generated PNG only when the file does not exist yet (so hand-made art is never overwritten).</summary>
        private static void EnsureGeneratedSprite(string assetPath, int width, int height, Action<Color32[], int, int> draw)
        {
            if (!File.Exists(ArtIO.ToAbsolute(assetPath)))
            {
                var pixels = new Color32[width * height];
                draw(pixels, width, height);
                ContentUtil.WriteIfChanged(assetPath, ContentUtil.EncodePng(pixels, width, height));
            }
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        }

        private static void DrawRing(Color32[] px, int width, int height)
        {
            float center = RingTextureSize * 0.5f;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - center) * (x + 0.5f - center) + (y + 0.5f - center) * (y + 0.5f - center));
                    if (d <= RingOuterRadius && d >= RingInnerRadius) px[y * width + x] = new Color32(255, 255, 255, 255);
                    else if (d < RingInnerRadius) px[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * RingFillAlpha));
                }
            }
        }

        /// <summary>Spike pointing +X: dark green shaft, yellow tip.</summary>
        private static void DrawThorn(Color32[] px, int width, int height)
        {
            var shaft = new Color32(36, 110, 48, 255);
            var tip = new Color32(250, 226, 60, 255);
            for (int x = 0; x < width; x++)
            {
                int half = Mathf.Max(0, Mathf.RoundToInt((width - 1 - x) * 0.4f));
                for (int y = 3 - half; y <= 4 + half; y++)
                    if (y >= 0 && y < height) px[y * width + x] = x >= width - 3 ? tip : shaft;
            }
        }

        private static TelegraphView BuildTelegraphPrefab(string prefabPath, string spritePath, Material unlit)
        {
            var go = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ContentUtil.LoadSprite(spritePath);
            if (unlit != null) sr.sharedMaterial = unlit;
            ContentUtil.SetSorting(sr, SortingLayers.GroundDetail, 5);
            var view = go.AddComponent<TelegraphView>();
            ContentUtil.Set(view, "_renderer", sr);
            GameObject prefab = ContentUtil.SavePrefab(go, prefabPath);
            return prefab != null ? prefab.GetComponent<TelegraphView>() : null;
        }

        private static EnemyProjectile BuildProjectilePrefab(Shared shared)
        {
            var go = new GameObject("EnemyProjectile") { layer = GameLayers.Projectile };
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = ProjectileRadius;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ContentUtil.LoadSprite(ThornSpritePath);
            if (shared.Unlit != null) sr.sharedMaterial = shared.Unlit;
            ContentUtil.SetSorting(sr, SortingLayers.Projectiles, 0);
            var projectile = go.AddComponent<EnemyProjectile>();
            ContentUtil.Set(projectile, "_body", rb);
            ContentUtil.Set(projectile, "_impactVfx", shared.ThornImpact);
            GameObject prefab = ContentUtil.SavePrefab(go, ProjectilePrefabPath);
            return prefab != null ? prefab.GetComponent<EnemyProjectile>() : null;
        }

        /// <summary>One-shot square-pixel particle burst driven by a PooledVfx on the prefab root.</summary>
        private static PooledVfx BuildParticleVfx(string prefabPath, Material material, Color colorA, Color colorB,
            int count, float speed, float size, float life, float radius)
        {
            var go = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.duration = life;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count + 8;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;

            ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystem.SizeOverLifetimeModule sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            if (material != null) psr.sharedMaterial = material;
            ContentUtil.SetSorting(psr, SortingLayers.Vfx, 0);

            var vfx = go.AddComponent<PooledVfx>();
            ContentUtil.Set(vfx, "_particles", new UnityEngine.Object[] { ps });
            ContentUtil.Set(vfx, "_lifetime", life + 0.1f);
            GameObject prefab = ContentUtil.SavePrefab(go, prefabPath);
            return prefab != null ? prefab.GetComponent<PooledVfx>() : null;
        }

        // ------------------------------------------------------------------ definitions

        private static EnemyDefinition EnsureDefinition(EnemySpec spec, bool reset)
        {
            ContentUtil.EnsureFolder(EnemyCatalog.DataDir);
            var def = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(spec.DefinitionPath);
            bool created = def == null;
            if (created)
            {
                def = ScriptableObject.CreateInstance<EnemyDefinition>();
                AssetDatabase.CreateAsset(def, spec.DefinitionPath);
            }
            if (!created && !reset) return def; // keep designer edits; use the reset menu to rewrite GDD values

            ContentUtil.Set(def, "_id", spec.Id);
            ContentUtil.Set(def, "_displayNameKey", "enemy." + spec.Id);
            ContentUtil.Set(def, "_maxHealth", spec.MaxHealth);
            ContentUtil.Set(def, "_moveSpeed", spec.MoveSpeed);
            ContentUtil.Set(def, "_knockbackResistance", spec.KnockbackResistance);
            ContentUtil.Set(def, "_detectionRange", spec.DetectionRange);
            ContentUtil.Set(def, "_preferredRange", spec.PreferredRange);
            ContentUtil.Set(def, "_retreatRangeRatio", spec.RetreatRangeRatio);
            ContentUtil.Set(def, "_attackRange", spec.AttackRange);
            ContentUtil.Set(def, "_attackDamage", spec.AttackDamage);
            ContentUtil.Set(def, "_telegraphTime", spec.TelegraphTime);
            ContentUtil.Set(def, "_activeTime", spec.ActiveTime);
            ContentUtil.Set(def, "_recoverTime", spec.RecoverTime);
            ContentUtil.Set(def, "_attackCooldown", spec.AttackCooldown);
            ContentUtil.Set(def, "_attackKnockback", spec.AttackKnockback);
            ContentUtil.Set(def, "_areaRadius", spec.AreaRadius);
            ContentUtil.Set(def, "_telegraphColor", spec.TelegraphColor);
            ContentUtil.Set(def, "_lungeDistance", spec.LungeDistance);
            ContentUtil.Set(def, "_lungeSpeed", spec.LungeSpeed);
            ContentUtil.Set(def, "_projectileSpeed", spec.ProjectileSpeed);
            ContentUtil.Set(def, "_projectileLifetime", spec.ProjectileLifetime);
            ContentUtil.Set(def, "_deathExplosionDelay", spec.DeathExplosionDelay);
            ContentUtil.Set(def, "_summonCount", spec.SummonCount);
            ContentUtil.Set(def, "_summonMaxAlive", spec.SummonMaxAlive);
            ContentUtil.Set(def, "_poise", spec.Poise);
            ContentUtil.Set(def, "_goldDropMin", spec.GoldMin);
            ContentUtil.Set(def, "_goldDropMax", spec.GoldMax);
            EditorUtility.SetDirty(def);
            return def;
        }

        // ------------------------------------------------------------------ enemy prefabs

        private static EnemyBrain BuildEnemyPrefab(EnemySpec spec, EnemyDefinition def, Shared shared,
            Dictionary<string, EnemyBrain> builtBrains, Dictionary<string, EnemyDefinition> definitions)
        {
            Shape shape = ComputeShape(spec);
            string[] dirs = EnemyArtRecipes.Directions(spec.Recipe);
            var root = new GameObject("Enemy_" + spec.Pascal) { layer = GameLayers.Enemy };
            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.linearDamping = 0f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var body = root.AddComponent<CircleCollider2D>();
            body.radius = shape.BodyRadius;
            body.offset = new Vector2(0f, shape.BodyCenterY);

            var health = root.AddComponent<Health>();
            ContentUtil.Set(health, "_team", Team.Enemy);
            ContentUtil.Set(health, "_maxHealth", def.MaxHealth);

            var knockback = root.AddComponent<KnockbackReceiver>();
            ContentUtil.Set(knockback, "_body", rb);
            ContentUtil.Set(knockback, "_resistanceMultiplier", 1f - def.KnockbackResistance);

            var group = root.AddComponent<SortingGroup>();
            group.sortingLayerName = SortingLayers.Entities;

            // Visual
            var visual = new GameObject("Visual") { layer = GameLayers.Enemy };
            visual.transform.SetParent(root.transform, false);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = ContentUtil.LoadSprite(spec.FramePath(EnemyAnims.Idle, dirs[0], 0));
            if (shared.Lit != null) sr.sharedMaterial = shared.Lit;
            ContentUtil.SetSorting(sr, SortingLayers.Entities, 0);
            var animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(spec.ControllerPath);
            if (animator.runtimeAnimatorController == null) ContentUtil.Fail("Animator controller missing: " + spec.ControllerPath);
            var flash = visual.AddComponent<SpriteFlash>();
            ContentUtil.Set(flash, "_renderers", new UnityEngine.Object[] { sr });

            // Shadow
            var shadow = new GameObject("Shadow") { layer = GameLayers.Enemy };
            shadow.transform.SetParent(root.transform, false);
            shadow.transform.localScale = new Vector3(shape.ShadowScale, shape.ShadowScale, 1f);
            var shadowSr = shadow.AddComponent<SpriteRenderer>();
            shadowSr.sprite = ContentUtil.LoadSprite(ShadowPath);
            ContentUtil.SetSorting(shadowSr, SortingLayers.Shadows, 0);

            // Hurtbox
            var hurt = new GameObject("Hurtbox") { layer = GameLayers.EnemyHurtbox };
            hurt.transform.SetParent(root.transform, false);
            var hurtCol = hurt.AddComponent<CircleCollider2D>();
            hurtCol.isTrigger = true;
            hurtCol.radius = Mathf.Max(HurtboxMinRadius, shape.HurtRadius);
            hurtCol.offset = new Vector2(0f, shape.HurtCenterY);
            var hurtbox = hurt.AddComponent<Hurtbox>();
            ContentUtil.Set(hurtbox, "_owner", health);
            ContentUtil.Set(hurtbox, "_knockback", knockback);

            // Hitbox (only attacks that damage through the body hitbox)
            Hitbox hitbox = null;
            if (spec.Attack == EnemyAttackKind.Lunge)
            {
                var hitGo = new GameObject("Hitbox") { layer = GameLayers.EnemyHitbox };
                hitGo.transform.SetParent(root.transform, false);
                hitGo.transform.localPosition = new Vector3(0f, shape.BodyCenterY, 0f);
                hitbox = hitGo.AddComponent<Hitbox>();
                ContentUtil.Set(hitbox, "_team", Team.Enemy);
            }

            // Behaviour components
            var separation = root.AddComponent<EnemySeparation>();
            ContentUtil.Set(separation, "_body", rb);

            var emitter = root.AddComponent<TelegraphEmitter>();
            ContentUtil.Set(emitter, "_ringPrefab", shared.Ring);
            ContentUtil.Set(emitter, "_linePrefab", shared.Line);
            ContentUtil.Set(emitter, "_flash", flash);
            ContentUtil.Set(emitter, "_sprite", sr);

            Component attack = AddAttack(root, spec, shape, shared, builtBrains, definitions);

            var brain = root.AddComponent<EnemyBrain>();
            ContentUtil.Set(brain, "_definition", def);
            ContentUtil.Set(brain, "_body", rb);
            ContentUtil.Set(brain, "_health", health);
            ContentUtil.Set(brain, "_knockback", knockback);
            ContentUtil.Set(brain, "_hitbox", hitbox);
            ContentUtil.Set(brain, "_separation", separation);
            ContentUtil.Set(brain, "_telegraph", emitter);
            ContentUtil.Set(brain, "_attackBehaviour", attack);

            var death = root.AddComponent<EnemyDeathHandler>();
            ContentUtil.Set(death, "_brain", brain);
            ContentUtil.Set(death, "_flash", flash);
            ContentUtil.Set(death, "_deathVfx", shared.DeathBurst);
            ContentUtil.Set(death, "_collidersToDisable", new UnityEngine.Object[] { body, hurtCol });

            var bridge = root.AddComponent<EnemyAnimatorBridge>();
            ContentUtil.Set(bridge, "_brain", brain);
            ContentUtil.Set(bridge, "_health", health);
            ContentUtil.Set(bridge, "_animator", animator);
            ContentUtil.Set(bridge, "_sprite", sr);
            ContentUtil.Set(bridge, "_artFacesRight", true);

            GameObject prefab = ContentUtil.SavePrefab(root, spec.PrefabPath);
            return prefab != null ? prefab.GetComponent<EnemyBrain>() : null;
        }

        /// <summary>Collider, hurtbox, hitbox and shadow sizes in units, derived from the first idle frame of the cropped art.</summary>
        private struct Shape
        {
            public float BodyRadius, BodyCenterY, HurtRadius, HurtCenterY, ShadowScale, HitRadius;
        }

        private static Shape ComputeShape(EnemySpec spec)
        {
            const float ppu = PixelArtImportPostprocessor.PixelsPerUnit;
            if (!EnemyArtImporter.TryGetIdleBounds(spec, out RectInt b, out int canvasW, out int canvasH))
            {
                ContentUtil.Fail(spec.Id + ": idle frame missing or empty; run Tools/Art/Import Enemy Art.");
                return new Shape { BodyRadius = 0.5f, BodyCenterY = 0.5f, HurtRadius = 0.6f, HurtCenterY = 0.5f, ShadowScale = 1f, HitRadius = 0.6f };
            }

            float w = b.width / ppu;
            float h = b.height / ppu;
            float floor = b.y / ppu;
            float radius = Mathf.Max(BodyMinRadius, BodyRadiusFactor * Mathf.Min(w, h));

            var shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowPath);
            float shadowWidth = shadowSprite != null ? shadowSprite.bounds.size.x : 1f;
            return new Shape
            {
                BodyRadius = radius,
                BodyCenterY = floor + radius,
                HurtRadius = Mathf.Max(radius + HurtboxPadding, HurtboxFactor * Mathf.Max(w, h)),
                HurtCenterY = floor + h * 0.5f,
                ShadowScale = Mathf.Max(ShadowMinScale, w * ShadowWidthFactor / shadowWidth),
                HitRadius = Mathf.Max(HitRadiusMin, radius + HitRadiusPadding)
            };
        }

        private static Component AddAttack(GameObject root, EnemySpec spec, Shape shape, Shared shared,
            Dictionary<string, EnemyBrain> builtBrains, Dictionary<string, EnemyDefinition> definitions)
        {
            switch (spec.Attack)
            {
                case EnemyAttackKind.Lunge:
                {
                    var lunge = root.AddComponent<LungeAttack>();
                    ContentUtil.Set(lunge, "_lineWidth", DefaultLungeLineWidth);
                    ContentUtil.Set(lunge, "_hitRadius", shape.HitRadius);
                    return lunge;
                }
                case EnemyAttackKind.Projectile:
                {
                    var projectile = root.AddComponent<ProjectileAttack>();
                    ContentUtil.Set(projectile, "_projectilePrefab", shared.Projectile);
                    return projectile;
                }
                case EnemyAttackKind.Slam:
                {
                    var slam = root.AddComponent<SlamAttack>();
                    ContentUtil.Set(slam, "_slamVfx", shared.Slam);
                    return slam;
                }
                case EnemyAttackKind.Explode:
                {
                    var explode = root.AddComponent<ExplodeAttack>();
                    ContentUtil.Set(explode, "_explosionVfx", shared.Explosion);
                    return explode;
                }
                default:
                {
                    var summon = root.AddComponent<SummonAttack>();
                    builtBrains.TryGetValue(EnemyCatalog.Rat, out EnemyBrain minion);
                    definitions.TryGetValue(EnemyCatalog.Rat, out EnemyDefinition minionDef);
                    if (minion == null) ContentUtil.Fail("rat prefab must be built before witch_doctor.");
                    ContentUtil.Set(summon, "_minionPrefab", minion);
                    ContentUtil.Set(summon, "_minionDefinition", minionDef);
                    ContentUtil.Set(summon, "_summonVfx", shared.Summon);
                    return summon;
                }
            }
        }
    }
}
