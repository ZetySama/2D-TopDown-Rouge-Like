using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Idempotent builder for the Phase 1 combat test scene: materials, ScriptableObjects, prefabs, volume profile and
    /// Assets/_Project/Scenes/Test_Combat.unity. Existing assets are reused (GUIDs kept); ScriptableObject values are never
    /// overwritten, only references are refreshed. All wiring goes through SerializedObject on private field names.
    /// </summary>
    public static class TestSceneBuilder
    {
        private const string LogTag = "[TestSceneBuilder] ";

        // Paths
        private const string ProjectRoot = "Assets/_Project";
        private const string ScenePath = ProjectRoot + "/Scenes/Test_Combat.unity";
        private const string LitMatPath = ProjectRoot + "/Art/Materials/mat_sprite_lit_flash.mat";
        private const string UnlitMatPath = ProjectRoot + "/Art/Materials/mat_sprite_unlit_flash.mat";
        private const string DamageMatPath = ProjectRoot + "/UI/Materials/mat_damage_number.mat";
        private const string PlayerConfigPath = ProjectRoot + "/Data/Player/PlayerConfig_Hero.asset";
        private const string FeelPath = ProjectRoot + "/Data/Feel/FeelSettings_Default.asset";
        private const string WeaponPath = ProjectRoot + "/Data/Weapons/Weapon_Sword.asset";
        private const string VolumePath = ProjectRoot + "/Settings/Volume_TestCombat.asset";
        private const string SlashPrefabPath = ProjectRoot + "/Prefabs/VFX/Vfx_Slash.prefab";
        private const string HitPrefabPath = ProjectRoot + "/Prefabs/VFX/Vfx_HitSpark.prefab";
        private const string DustPrefabPath = ProjectRoot + "/Prefabs/VFX/Vfx_DustPuff.prefab";
        private const string DamagePrefabPath = ProjectRoot + "/Prefabs/UI/DamageNumber.prefab";
        private const string PlayerPrefabPath = ProjectRoot + "/Prefabs/Player/Player.prefab";
        private const string DummyPrefabPath = ProjectRoot + "/Prefabs/Enemies/TrainingDummy.prefab";

        // Art
        private const string HeroControllerPath = ProjectRoot + "/Art/Characters/Hero/Anim/Hero.controller";
        private const string HeroIdlePath = ProjectRoot + "/Art/Characters/Hero/Frames/hero_idle_s_00.png";
        private const string ShadowPath = ProjectRoot + "/Art/Characters/shadow_blob.png";
        private const string SwordPath = ProjectRoot + "/Art/Weapons/weapon_sword.png";
        private const string DummySpritePath = ProjectRoot + "/Art/Enemies/Placeholders/enemy_dummy.png";
        private const string SlashSheetPath = ProjectRoot + "/Art/VFX/vfx_slash_sheet.png";
        private const string HitSheetPath = ProjectRoot + "/Art/VFX/vfx_hit_spark_sheet.png";
        private const string DustSheetPath = ProjectRoot + "/Art/VFX/vfx_dust_puff_sheet.png";
        private const string InputActionsPath = ProjectRoot + "/Settings/Input/EmberWickControls.inputactions";
        private const string LegacyFontPath = "Assets/_Project/Art/Fonts/BoldPixelsTR SDF.asset";

        // Tiles
        private const string TileRulesDir = "Assets/ThirdParty/MysticWoods/tilesets/Tile Rules/";
        private const string GrassTilePath = "Assets/_Project/Art/Environment/Forest/tile_forest_grass.asset";
        private const string WallTilePath = TileRulesDir + "ForeGround.asset";
        private const string DecorTilePath = TileRulesDir + "Random Plant.asset";
        private const string HudPrefabPath = ProjectRoot + "/Prefabs/UI/HUD.prefab";
        private const int DecorCount = 60;
        private const int DecorSeed = 20260101;

        // Arena: inner play area 30 x 18, one-tile wall ring around it.
        private const int HalfWidth = 15;
        private const int HalfHeight = 9;

        // Resolved by name so a missing optional package cannot break compilation of the whole editor assembly.
        private const string CamPixelPerfectType = "Unity.Cinemachine.CinemachinePixelPerfect, Unity.Cinemachine";
        private const string PixelPerfectType = "UnityEngine.Rendering.Universal.PixelPerfectCamera, Unity.RenderPipelines.Universal.Runtime";

        private const float PixelsPerUnit = 16f;
        private const int RefResX = 480;
        private const int RefResY = 270;

        private static int _errors;

        [MenuItem("Tools/Setup/Build Test Combat Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError(LogTag + "Exit Play Mode first.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            _errors = 0;
            try
            {
                // New scene first: switching scenes unloads unreferenced assets, which would invalidate fresh asset references.
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                Material lit = EnsureMaterial(LitMatPath, "EmberWick/Sprite-Lit-Flash");
                Material unlit = EnsureMaterial(UnlitMatPath, "EmberWick/Sprite-Unlit-Flash");
                PlayerConfig playerConfig = EnsureScriptable<PlayerConfig>(PlayerConfigPath);
                FeelSettings feel = EnsureScriptable<FeelSettings>(FeelPath);
                WeaponDefinition weapon = EnsureScriptable<WeaponDefinition>(WeaponPath);
                VolumeProfile volumeProfile = EnsureVolumeProfile();
                AssetDatabase.SaveAssets();

                SpriteSheetPlayer slash = BuildSheetVfx(SlashPrefabPath, SlashSheetPath, 30f, 0, unlit);
                SpriteSheetPlayer hit = BuildSheetVfx(HitPrefabPath, HitSheetPath, 24f, 5, unlit);
                BuildSheetVfx(DustPrefabPath, DustSheetPath, 20f, 0, unlit);
                DamageNumber damageNumber = BuildDamageNumber();
                ConfigureWeapon(weapon, slash, hit);
                GameObject playerPrefab = BuildPlayerPrefab(lit, playerConfig, weapon);
                GameplayWiring.WirePlayerPrefab();
                playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayWiring.PlayerPrefabPath);
                GameObject dummyPrefab = BuildDummyPrefab(lit);

                BuildSceneContent(scene, feel, volumeProfile, damageNumber, unlit, playerPrefab, dummyPrefab);

                GameplayWiring.AddRunSystems(scene);
                var hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath);
                if (hudPrefab != null) ((GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, scene)).name = "HUD";
                else Debug.LogWarning(LogTag + "HUD prefab missing; run Tools/Setup/Build HUD Prefab first.");

                AssetDatabase.SaveAssets();
                EditorSceneManager.SaveScene(scene, ScenePath);
                RegisterInBuildSettings();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                if (_errors == 0) Debug.Log(LogTag + "Test_Combat scene built: " + ScenePath);
                else Debug.LogWarning(LogTag + "Finished with " + _errors + " problem(s). See errors above.");
            }
            catch (Exception e)
            {
                Debug.LogError(LogTag + "Build failed: " + e);
            }
        }

        // ------------------------------------------------------------------ assets

        private static Material EnsureMaterial(string path, string shaderName)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            Shader shader = Shader.Find(shaderName);
            if (shader == null) { Fail("Shader not found: " + shaderName); return null; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static T EnsureScriptable<T>(string path) where T : ScriptableObject
        {
            EnsureFolder(Path.GetDirectoryName(path));
            var so = AssetDatabase.LoadAssetAtPath<T>(path);
            if (so != null) return so;
            so = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(so, path);
            return so;
        }

        private static VolumeProfile EnsureVolumeProfile()
        {
            EnsureFolder(Path.GetDirectoryName(VolumePath));
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumePath);
            }

            Bloom bloom = EnsureOverride<Bloom>(profile);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(0.6f);
            Vignette vignette = EnsureOverride<Vignette>(profile);
            vignette.intensity.Override(0.25f);
            vignette.smoothness.Override(0.4f);
            ColorAdjustments color = EnsureOverride<ColorAdjustments>(profile);
            color.contrast.Override(8f);
            color.saturation.Override(10f);
            ChromaticAberration chroma = EnsureOverride<ChromaticAberration>(profile);
            chroma.intensity.Override(0f);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static T EnsureOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T component))
            {
                component = profile.Add<T>(false);
                component.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            component.active = true;
            EditorUtility.SetDirty(component);
            return component;
        }

        private static void ConfigureWeapon(WeaponDefinition weapon, SpriteSheetPlayer slash, SpriteSheetPlayer hit)
        {
            Sprite sword = LoadSprite(SwordPath);
            Set(weapon, "_heldSprite", sword);
            Set(weapon, "_icon", sword);
            Set(weapon, "_slashVfxPrefab", slash);
            Set(weapon, "_hitVfxPrefab", hit);
            EditorUtility.SetDirty(weapon);
        }

        // ------------------------------------------------------------------ prefabs

        private static SpriteSheetPlayer BuildSheetVfx(string prefabPath, string sheetPath, float fps, int orderInLayer, Material material)
        {
            Sprite[] frames = LoadSheetSprites(sheetPath);
            var go = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            var sr = go.AddComponent<SpriteRenderer>();
            if (frames.Length > 0) sr.sprite = frames[0];
            if (material != null) sr.sharedMaterial = material;
            SetSorting(sr, SortingLayers.Vfx, orderInLayer);
            var player = go.AddComponent<SpriteSheetPlayer>();
            Set(player, "_renderer", sr);
            Set(player, "_frames", frames);
            Set(player, "_fps", fps);
            Set(player, "_loop", false);
            Set(player, "_despawnOnComplete", true);
            GameObject prefab = SavePrefab(go, prefabPath);
            return prefab != null ? prefab.GetComponent<SpriteSheetPlayer>() : null;
        }

        private static DamageNumber BuildDamageNumber()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LegacyFontPath);
            if (font == null)
            {
                font = TMP_Settings.defaultFontAsset;
                Debug.LogWarning(LogTag + "BoldPixels1 font not found, using the TMP default font.");
            }

            var go = new GameObject("DamageNumber");
            var text = go.AddComponent<TextMeshPro>();
            if (font != null) text.font = font;
            text.text = "0";
            text.fontSize = 6f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.rectTransform.sizeDelta = new Vector2(8f, 2f);

            Material outline = EnsureOutlineMaterial(font);
            if (outline != null) text.fontSharedMaterial = outline;
            SetSorting(go.GetComponent<Renderer>(), SortingLayers.Vfx, 100);

            var number = go.AddComponent<DamageNumber>();
            Set(number, "_text", text);
            GameObject prefab = SavePrefab(go, DamagePrefabPath);
            return prefab != null ? prefab.GetComponent<DamageNumber>() : null;
        }

        private static Material EnsureOutlineMaterial(TMP_FontAsset font)
        {
            if (font == null || font.material == null) return null;
            EnsureFolder(Path.GetDirectoryName(DamageMatPath));
            var mat = AssetDatabase.LoadAssetAtPath<Material>(DamageMatPath);
            if (mat == null)
            {
                mat = new Material(font.material) { name = Path.GetFileNameWithoutExtension(DamageMatPath) };
                AssetDatabase.CreateAsset(mat, DamageMatPath);
            }
            if (mat.HasProperty("_OutlineWidth"))
            {
                mat.EnableKeyword("OUTLINE_ON");
                mat.SetFloat("_OutlineWidth", 0.25f);
                mat.SetColor("_OutlineColor", Color.black);
            }
            else Debug.LogWarning(LogTag + "Font shader has no outline properties; damage numbers will have no outline.");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildPlayerPrefab(Material lit, PlayerConfig config, WeaponDefinition weapon)
        {
            var root = new GameObject("Player") { layer = GameLayers.Player };
            var rb = root.AddComponent<Rigidbody2D>();
            ConfigureDynamicBody(rb, 0f);
            var col = root.AddComponent<CircleCollider2D>();
            col.radius = 0.3f;
            col.offset = new Vector2(0f, 0.25f);
            var health = root.AddComponent<Health>();
            Set(health, "_team", Team.Player);
            Set(health, "_maxHealth", config.MaxHealth);
            var knockback = root.AddComponent<KnockbackReceiver>();
            Set(knockback, "_body", rb);
            var group = root.AddComponent<SortingGroup>();
            group.sortingLayerName = SortingLayers.Entities;

            var visual = new GameObject("Visual") { layer = GameLayers.Player };
            visual.transform.SetParent(root.transform, false);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(HeroIdlePath);
            if (lit != null) sr.sharedMaterial = lit;
            SetSorting(sr, SortingLayers.Entities, 0);
            var animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HeroControllerPath);
            if (animator.runtimeAnimatorController == null) Fail("Animator controller missing: " + HeroControllerPath);
            var flash = visual.AddComponent<SpriteFlash>();
            Set(flash, "_renderers", new UnityEngine.Object[] { sr });

            AddShadow(root.transform);

            var hurt = new GameObject("Hurtbox") { layer = GameLayers.PlayerHurtbox };
            hurt.transform.SetParent(root.transform, false);
            var hurtCol = hurt.AddComponent<CircleCollider2D>();
            hurtCol.isTrigger = true;
            hurtCol.radius = 0.3f;
            hurtCol.offset = new Vector2(0f, 0.5f);
            var hurtbox = hurt.AddComponent<Hurtbox>();
            Set(hurtbox, "_owner", health);
            Set(hurtbox, "_knockback", knockback);

            var weaponGo = new GameObject("Weapon") { layer = GameLayers.Player };
            weaponGo.transform.SetParent(root.transform, false);
            weaponGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            var pivot = new GameObject("Pivot");
            pivot.transform.SetParent(weaponGo.transform, false);
            var held = new GameObject("Held");
            held.transform.SetParent(pivot.transform, false);
            held.transform.localPosition = new Vector3(0.4f, 0f, 0f);
            var heldSr = held.AddComponent<SpriteRenderer>();
            heldSr.sprite = LoadSprite(SwordPath);
            if (lit != null) heldSr.sharedMaterial = lit;
            SetSorting(heldSr, SortingLayers.Entities, 1);
            var hitboxGo = new GameObject("Hitbox") { layer = GameLayers.PlayerHitbox };
            hitboxGo.transform.SetParent(weaponGo.transform, false);
            var hitbox = hitboxGo.AddComponent<Hitbox>();
            Set(hitbox, "_team", Team.Player);
            var weaponCtrl = weaponGo.AddComponent<WeaponController>();
            Set(weaponCtrl, "_startingWeapon", weapon);
            Set(weaponCtrl, "_owner", root);
            Set(weaponCtrl, "_team", Team.Player);
            Set(weaponCtrl, "_pivot", pivot.transform);
            Set(weaponCtrl, "_heldRenderer", heldSr);
            Set(weaponCtrl, "_hitbox", hitbox);

            var playerAnimator = root.AddComponent<PlayerAnimator>();
            Set(playerAnimator, "_animator", animator);
            Set(playerAnimator, "_renderer", sr);
            var controller = root.AddComponent<PlayerController>();
            Set(controller, "_config", config);
            Set(controller, "_health", health);
            Set(controller, "_body", rb);
            Set(controller, "_weapon", weaponCtrl);
            Set(controller, "_animator", playerAnimator);
            Set(controller, "_knockback", knockback);

            return SavePrefab(root, PlayerPrefabPath);
        }

        private static GameObject BuildDummyPrefab(Material lit)
        {
            var root = new GameObject("TrainingDummy") { layer = GameLayers.Enemy };
            var rb = root.AddComponent<Rigidbody2D>();
            ConfigureDynamicBody(rb, 12f);
            var col = root.AddComponent<CircleCollider2D>();
            col.radius = 0.35f;
            col.offset = new Vector2(0f, 0.3f);
            var health = root.AddComponent<Health>();
            Set(health, "_team", Team.Enemy);
            Set(health, "_maxHealth", 200f);
            var knockback = root.AddComponent<KnockbackReceiver>();
            Set(knockback, "_body", rb);
            var group = root.AddComponent<SortingGroup>();
            group.sortingLayerName = SortingLayers.Entities;

            var visual = new GameObject("Visual") { layer = GameLayers.Enemy };
            visual.transform.SetParent(root.transform, false);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(DummySpritePath);
            if (lit != null) sr.sharedMaterial = lit;
            SetSorting(sr, SortingLayers.Entities, 0);
            var flash = visual.AddComponent<SpriteFlash>();
            Set(flash, "_renderers", new UnityEngine.Object[] { sr });

            AddShadow(root.transform);

            var hurt = new GameObject("Hurtbox") { layer = GameLayers.EnemyHurtbox };
            hurt.transform.SetParent(root.transform, false);
            var hurtCol = hurt.AddComponent<CircleCollider2D>();
            hurtCol.isTrigger = true;
            hurtCol.radius = 0.35f;
            hurtCol.offset = new Vector2(0f, 0.45f);
            var hurtbox = hurt.AddComponent<Hurtbox>();
            Set(hurtbox, "_owner", health);
            Set(hurtbox, "_knockback", knockback);

            var dummy = root.AddComponent<TrainingDummy>();
            Set(dummy, "_health", health);
            Set(dummy, "_body", rb);
            Set(dummy, "_knockback", knockback);
            Set(dummy, "_visual", visual.transform);
            Set(dummy, "_bodyCollider", col);

            return SavePrefab(root, DummyPrefabPath);
        }

        private static void ConfigureDynamicBody(Rigidbody2D rb, float linearDamping)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.linearDamping = linearDamping;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        private static void AddShadow(Transform parent)
        {
            var shadow = new GameObject("Shadow") { layer = parent.gameObject.layer };
            shadow.transform.SetParent(parent, false);
            var sr = shadow.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(ShadowPath);
            SetSorting(sr, SortingLayers.Shadows, 0);
        }

        // ------------------------------------------------------------------ scene

        private static void BuildSceneContent(Scene scene, FeelSettings feel, VolumeProfile profile, DamageNumber damageNumber,
            Material ghostMaterial, GameObject playerPrefab, GameObject dummyPrefab)
        {
            // Player first: the camera follows it.
            var player = PrefabUtility.InstantiatePrefab(playerPrefab, scene) as GameObject;
            player.transform.position = Vector3.zero;

            Volume volume = BuildLighting(profile);
            BuildSystems(feel, volume, damageNumber, ghostMaterial);
            BuildCamera(player.transform, feel);
            BuildWorld();

            Vector3[] dummyPositions = { new Vector3(4f, 1f), new Vector3(5f, -2f), new Vector3(-4f, 2f) };
            for (int i = 0; i < dummyPositions.Length; i++)
            {
                var dummy = PrefabUtility.InstantiatePrefab(dummyPrefab, scene) as GameObject;
                dummy.name = "TrainingDummy_" + (i + 1);
                dummy.transform.position = dummyPositions[i];
            }

            BuildEventSystem();
        }

        private static Volume BuildLighting(VolumeProfile profile)
        {
            var root = new GameObject("Lighting");
            var lightGo = new GameObject("Global Light 2D");
            lightGo.transform.SetParent(root.transform, false);
            var light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = new Color(1f, 0.93f, 0.8f);
            light.intensity = 0.9f;

            var volGo = new GameObject("Global Volume");
            volGo.transform.SetParent(root.transform, false);
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            return volume;
        }

        private static void BuildSystems(FeelSettings feel, Volume volume, DamageNumber damageNumber, Material ghostMaterial)
        {
            var systems = new GameObject("Systems");
            var time = systems.AddComponent<TimeService>();
            var pool = systems.AddComponent<PoolService>();
            var input = systems.AddComponent<InputService>();
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (actions == null) Fail("Input actions missing: " + InputActionsPath);
            Set(input, "_actions", actions);
            var boot = systems.AddComponent<Bootstrapper>();
            Set(boot, "_time", time);
            Set(boot, "_pool", pool);
            Set(boot, "_input", input);

            var feelGo = new GameObject("Feel");
            feelGo.transform.SetParent(systems.transform, false);
            var screen = feelGo.AddComponent<ScreenFeedback>();
            Set(screen, "_volume", volume);
            Set(screen, "_settings", feel);
            var ghosts = feelGo.AddComponent<DashAfterImage>();
            Set(ghosts, "_settings", feel);
            Set(ghosts, "_ghostMaterial", ghostMaterial);
            var director = feelGo.AddComponent<FeelDirector>();
            Set(director, "_settings", feel);
            Set(director, "_damageNumberPrefab", damageNumber);
            Set(director, "_screenFeedback", screen);
            Set(director, "_dashAfterImage", ghosts);
        }

        private static void BuildCamera(Transform follow, FeelSettings feel)
        {
            var root = new GameObject("Camera");
            float orthoSize = RefResY * 0.5f / PixelsPerUnit;

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(root.transform, false);
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.08f, 0.05f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<CinemachineBrain>();

            Component ppc = AddByTypeName(camGo, PixelPerfectType);
            if (ppc != null)
            {
                Set(ppc, "m_AssetsPPU", (int)PixelsPerUnit);
                Set(ppc, "m_RefResolutionX", RefResX);
                Set(ppc, "m_RefResolutionY", RefResY);
                Set(ppc, "m_UpscaleRT", true);
                Set(ppc, "m_PixelSnapping", false);
                Set(ppc, "m_CropFrame", 0);
                Set(ppc, "m_GridSnapping", 0);
            }

            var cmGo = new GameObject("CM Player");
            cmGo.transform.SetParent(root.transform, false);
            cmGo.transform.position = new Vector3(0f, 0f, -10f);
            var cm = cmGo.AddComponent<CinemachineCamera>();
            LensSettings lens = cm.Lens;
            lens.OrthographicSize = orthoSize;
            cm.Lens = lens;
            cm.Follow = follow;
            var composer = cmGo.AddComponent<CinemachinePositionComposer>();
            Set(composer, "Damping", new Vector3(0.4f, 0.4f, 0f));
            Set(composer, "Lookahead.Enabled", true);
            Set(composer, "Lookahead.Time", 0.12f);
            Set(composer, "Lookahead.Smoothing", 8f);
            cmGo.AddComponent<CinemachineImpulseListener>();
            AddByTypeName(cmGo, CamPixelPerfectType);

            var fxGo = new GameObject("CameraFx");
            fxGo.transform.SetParent(root.transform, false);
            var source = fxGo.AddComponent<CinemachineImpulseSource>();
            Set(source, "ImpulseDefinition.ImpulseDuration", 0.18f);
            var fx = fxGo.AddComponent<CameraFxService>();
            Set(fx, "_impulseSource", source);
            Set(fx, "_camera", cm);
            Set(fx, "_settings", feel);
        }

        private static void BuildWorld()
        {
            var world = new GameObject("World");
            var gridGo = new GameObject("Grid", typeof(Grid));
            gridGo.transform.SetParent(world.transform, false);
            gridGo.GetComponent<Grid>().cellSize = Vector3.one;

            TileBase grass = LoadTile(GrassTilePath);
            TileBase wall = LoadTile(WallTilePath);

            Tilemap ground = CreateTilemap(gridGo.transform, "Ground", SortingLayers.Ground, 0, GameLayers.Default);
            Tilemap walls = CreateTilemap(gridGo.transform, "Walls", SortingLayers.GroundDetail, 0, GameLayers.Walls);

            int minX = -HalfWidth - 1, maxX = HalfWidth, minY = -HalfHeight - 1, maxY = HalfHeight;
            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    if (grass != null) ground.SetTile(cell, grass);
                    bool border = x == minX || x == maxX || y == minY || y == maxY;
                    if (border && wall != null) walls.SetTile(cell, wall);
                }
            }
            ground.CompressBounds();
            walls.CompressBounds();

            var wallCollider = walls.gameObject.AddComponent<TilemapCollider2D>();
            var wallBody = walls.gameObject.AddComponent<Rigidbody2D>();
            wallBody.bodyType = RigidbodyType2D.Static;
            walls.gameObject.AddComponent<CompositeCollider2D>();
            wallCollider.compositeOperation = Collider2D.CompositeOperation.Merge;

            BuildBounds(world.transform);
            BuildDecor(gridGo.transform);
        }

        // Guaranteed blockers on the inner edge, independent of the wall tiles' physics shapes.
        private static void BuildBounds(Transform parent)
        {
            var go = new GameObject("ArenaBounds") { layer = GameLayers.Walls };
            go.transform.SetParent(parent, false);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            const float thickness = 1f;
            float w = HalfWidth * 2f, h = HalfHeight * 2f;
            AddBox(go, new Vector2(0f, HalfHeight + thickness * 0.5f), new Vector2(w + 2f * thickness, thickness));
            AddBox(go, new Vector2(0f, -HalfHeight - thickness * 0.5f), new Vector2(w + 2f * thickness, thickness));
            AddBox(go, new Vector2(HalfWidth + thickness * 0.5f, 0f), new Vector2(thickness, h));
            AddBox(go, new Vector2(-HalfWidth - thickness * 0.5f, 0f), new Vector2(thickness, h));
        }

        private static void AddBox(GameObject go, Vector2 center, Vector2 size)
        {
            var box = go.AddComponent<BoxCollider2D>();
            box.offset = center;
            box.size = size;
        }

        private static void BuildDecor(Transform grid)
        {
            Tilemap decor = CreateTilemap(grid, "Decor", SortingLayers.GroundDetail, 1, GameLayers.Default);
            var rng = new System.Random(DecorSeed);
            var used = new HashSet<Vector3Int>();
            TileBase tile = LoadTile(DecorTilePath);
            for (int i = 0; i < DecorCount; i++)
            {
                // Scattered plants over the whole arena (Random Plant picks the variant per cell).
                var cell = new Vector3Int(rng.Next(-HalfWidth, HalfWidth), rng.Next(-HalfHeight, HalfHeight), 0);
                if (tile == null || !used.Add(cell)) continue;
                decor.SetTile(cell, tile);
            }
        }

        private static Tilemap CreateTilemap(Transform parent, string name, string sortingLayer, int order, int layer)
        {
            var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer)) { layer = layer };
            go.transform.SetParent(parent, false);
            SetSorting(go.GetComponent<TilemapRenderer>(), sortingLayer, order);
            return go.GetComponent<Tilemap>();
        }

        private static void BuildEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
            var module = go.AddComponent<InputSystemUIInputModule>();
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (actions == null) return;
            module.actionsAsset = actions;
            module.point = FindUiReference("Point");
            module.leftClick = FindUiReference("Click");
            module.scrollWheel = FindUiReference("ScrollWheel");
            module.move = FindUiReference("Navigate");
            module.submit = FindUiReference("Submit");
            module.cancel = FindUiReference("Cancel");
            module.deselectOnBackgroundClick = false;
        }

        private static InputActionReference FindUiReference(string actionName)
        {
            foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(InputActionsPath))
            {
                if (o is InputActionReference r && r.action != null && r.action.actionMap != null
                    && r.action.actionMap.name == "UI" && r.action.name == actionName)
                    return r;
            }
            Fail("InputActionReference not found: UI/" + actionName);
            return null;
        }

        private static void RegisterInBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (s.path == ScenePath) continue;
                if (s.path.Replace('\\', '/').Contains("/_Legacy/")) continue;
                list.Add(s);
            }
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ------------------------------------------------------------------ helpers

        private static GameObject SavePrefab(GameObject go, string path)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            if (prefab == null) Fail("Could not save prefab: " + path);
            return prefab;
        }

        private static Sprite LoadSprite(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) Fail("Sprite missing: " + path);
            return s;
        }

        private static Sprite[] LoadSheetSprites(string path)
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
            if (sprites.Length == 0) Fail("No sprites found in sheet: " + path);
            return sprites;
        }

        private static TileBase LoadTile(string path)
        {
            var t = AssetDatabase.LoadAssetAtPath<TileBase>(path);
            if (t == null) Fail("Tile missing: " + path);
            return t;
        }

        private static void SetSorting(Renderer r, string layerName, int order)
        {
            if (r == null) return;
            if (!SortingLayer.layers.Any(l => l.name == layerName)) { Fail("Sorting layer missing: " + layerName); return; }
            r.sortingLayerName = layerName;
            r.sortingOrder = order;
        }

        private static Component AddByTypeName(GameObject go, string typeName)
        {
            Type t = Type.GetType(typeName);
            if (t == null)
            {
                string simple = typeName.Split(',')[0].Trim();
                t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(simple, false)).FirstOrDefault(x => x != null);
            }
            if (t == null) { Fail("Type not found: " + typeName); return null; }
            return go.AddComponent(t);
        }

        private static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void Fail(string message)
        {
            _errors++;
            Debug.LogError(LogTag + message);
        }

        /// <summary>Writes a serialized (private) field by name. Logs a clear error when the field or value type does not match.</summary>
        private static void Set(UnityEngine.Object target, string field, object value)
        {
            if (target == null) { Fail("Cannot set '" + field + "' on a null target."); return; }
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Fail(target.GetType().Name + " has no serialized field '" + field + "'."); return; }

            switch (value)
            {
                case null:
                    if (p.propertyType == SerializedPropertyType.ObjectReference) p.objectReferenceValue = null;
                    break;
                case Enum e:
                    p.enumValueIndex = Array.IndexOf(Enum.GetValues(e.GetType()), e);
                    break;
                case UnityEngine.Object o:
                    p.objectReferenceValue = o;
                    if (p.objectReferenceValue != o)
                        Fail(target.GetType().Name + "." + field + ": object of type " + o.GetType().Name + " is not assignable.");
                    break;
                case bool b: p.boolValue = b; break;
                case int i:
                    if (p.propertyType == SerializedPropertyType.Float) p.floatValue = i;
                    else if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = i;
                    else p.intValue = i;
                    break;
                case float f: p.floatValue = f; break;
                case string s: p.stringValue = s; break;
                case Color c: p.colorValue = c; break;
                case Vector3 v3: p.vector3Value = v3; break;
                case Vector2 v2: p.vector2Value = v2; break;
                case IList list when p.isArray:
                    p.arraySize = list.Count;
                    for (int n = 0; n < list.Count; n++)
                        p.GetArrayElementAtIndex(n).objectReferenceValue = list[n] as UnityEngine.Object;
                    break;
                default:
                    Fail(target.GetType().Name + "." + field + ": unsupported value type " + value.GetType().Name);
                    return;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
