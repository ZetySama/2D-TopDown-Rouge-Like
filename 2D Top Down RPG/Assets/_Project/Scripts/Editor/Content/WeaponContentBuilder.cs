using System.Globalization;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEditor;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Builds Weapon_Bow / Weapon_Staff (GDD 5), their held sprites and projectile prefabs, plus the 5 AbilityDefinitions
    /// (GDD 6). Idempotent: existing assets are overwritten with the GDD values. Enemy prefabs are not touched here;
    /// use "Add Status Hosts To Enemies" for that.
    /// </summary>
    public static class WeaponContentBuilder
    {
        private const string LogTag = "[WeaponContent] ";
        private const string Root = "Assets/_Project";
        private const string WeaponArtDir = Root + "/Art/Weapons";
        private const string VfxArtDir = Root + "/Art/VFX";
        private const string WeaponDataDir = Root + "/Data/Weapons";
        private const string AbilityDataDir = Root + "/Data/Abilities";
        private const string AbilityIconDir = Root + "/Art/UI/Icons/Abilities";
        private const string ProjectileDir = Root + "/Prefabs/Projectiles";
        private const string UnlitMatPath = Root + "/Art/Materials/mat_sprite_unlit_flash.mat";
        private const int OrbSize = 8;
        private const float ArrowRadius = 0.2f;
        private const float OrbRadius = 0.25f;

        [MenuItem("Tools/Setup/Build Weapon Content")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError(LogTag + "Exit Play Mode first."); return; }
            ContentUtil.ResetErrors();
            ContentUtil.EnsureFolder(WeaponDataDir);
            ContentUtil.EnsureFolder(AbilityDataDir);
            ContentUtil.EnsureFolder(AbilityIconDir);
            ContentUtil.EnsureFolder(ProjectileDir);

            Sprite bowSprite = CopySprite("Assets/_Legacy/RootLoose/Bow 1.png", WeaponArtDir + "/weapon_bow.png");
            Sprite staffSprite = CopySprite("Assets/_Legacy/RootLoose/Staff.png", WeaponArtDir + "/weapon_staff.png");
            Sprite arrowSprite = CopySprite("Assets/_Legacy/RootLoose/Arrow.png", VfxArtDir + "/vfx_arrow.png");
            Sprite orbSprite = EnsureOrbSprite(VfxArtDir + "/vfx_orb_purple.png", new Color32(180, 110, 255, 255), new Color32(235, 210, 255, 255));
            Sprite spiritSprite = EnsureOrbSprite(VfxArtDir + "/vfx_orb_spirit.png", new Color32(110, 220, 255, 255), new Color32(220, 250, 255, 255));

            PooledVfx impact = Load<PooledVfx>(Root + "/Prefabs/VFX/Vfx_ThornImpact.prefab");
            PooledVfx explosion = Load<PooledVfx>(Root + "/Prefabs/VFX/Vfx_Explosion.prefab");
            TelegraphView ring = Load<TelegraphView>(Root + "/Prefabs/Enemies/Shared/TelegraphRing.prefab");

            PlayerProjectile arrow = BuildProjectile("Projectile_Arrow", arrowSprite, ArrowRadius, impact);
            PlayerProjectile orb = BuildProjectile("Projectile_Orb", orbSprite, OrbRadius, impact);
            PlayerProjectile spiritBolt = BuildProjectile("Projectile_SpiritBolt", spiritSprite, OrbRadius, impact);
            SpiritOrb spirit = BuildSpirit(spiritSprite);

            BuildBow(bowSprite, arrow);
            BuildStaff(staffSprite, orb, ring, explosion);
            BuildAbilities(spirit, spiritBolt, Load<PooledVfx>(Root + "/Prefabs/VFX/Vfx_Slam.prefab"), Load<PooledVfx>(Root + "/Prefabs/VFX/Vfx_Summon.prefab"));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (ContentUtil.Errors == 0) Debug.Log(LogTag + "Built bow, staff, projectiles and 5 abilities.");
            else Debug.LogWarning(LogTag + "Finished with " + ContentUtil.Errors + " problem(s).");
        }

        [MenuItem("Tools/Setup/Add Status Hosts To Enemies")]
        public static void AddStatusHosts()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab Enemy_", new[] { Root + "/Prefabs/Enemies" });
            int added = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject contents = PrefabUtility.LoadPrefabContents(path);
                if (contents.GetComponent<Health>() != null && contents.GetComponent<StatusEffectHost>() == null)
                {
                    contents.AddComponent<StatusEffectHost>();
                    PrefabUtility.SaveAsPrefabAsset(contents, path);
                    added++;
                }
                PrefabUtility.UnloadPrefabContents(contents);
            }
            Debug.Log(LogTag + "StatusEffectHost added to " + added + " enemy prefab(s).");
        }

        // ------------------------------------------------------------------ weapons

        private static void BuildBow(Sprite held, PlayerProjectile arrow)
        {
            string json = "{\"_id\":\"bow\",\"_displayNameKey\":\"weapon.bow.name\",\"_behaviour\":1,\"_baseDamage\":14,"
                + "\"_combo\":[" + Attack(1f, 0.08f, 0.02f, 0.35f, 0.5f, 0.6f, false) + "],"
                + "\"_special\":" + Attack(60f / 14f, 0.0f, 0.05f, 0.25f, 1.5f, 1.2f, true) + ","
                + "\"_specialCooldown\":0,"
                + "\"_ranged\":{\"_projectileSpeed\":18,\"_projectileRange\":12,\"_primaryMaxHits\":1,\"_primaryBounces\":0,"
                + "\"_chargedSpeed\":26,\"_chargedRange\":14,\"_chargedMaxHits\":3,\"_chargeTime\":1,\"_chargeHold\":0.8,"
                + "\"_chargeMoveMultiplier\":0.7,\"_minChargeFraction\":0.3}}";
            WeaponDefinition def = Weapon("Weapon_Bow", json);
            ContentUtil.Set(def, "_heldSprite", held);
            ContentUtil.Set(def, "_icon", held);
            ContentUtil.Set(def, "_projectilePrefab", arrow);
            ContentUtil.Set(def, "_chargedProjectilePrefab", arrow);
            EditorUtility.SetDirty(def);
        }

        private static void BuildStaff(Sprite held, PlayerProjectile orb, TelegraphView ring, PooledVfx blast)
        {
            string json = "{\"_id\":\"staff\",\"_displayNameKey\":\"weapon.staff.name\",\"_behaviour\":2,\"_baseDamage\":12,"
                + "\"_combo\":[" + Attack(1f, 0.1f, 0.02f, 0.48f, 0.4f, 0.8f, false) + "],"
                + "\"_special\":" + Attack(45f / 12f, 0.15f, 0.05f, 0.3f, 2.5f, 1.2f, true) + ","
                + "\"_specialCooldown\":4,"
                + "\"_ranged\":{\"_projectileSpeed\":12,\"_projectileRange\":9,\"_primaryMaxHits\":1,\"_primaryBounces\":2,"
                + "\"_blastRadius\":2.5,\"_blastDelay\":0.7,\"_blastCastDistance\":5}}";
            WeaponDefinition def = Weapon("Weapon_Staff", json);
            ContentUtil.Set(def, "_heldSprite", held);
            ContentUtil.Set(def, "_icon", held);
            ContentUtil.Set(def, "_projectilePrefab", orb);
            ContentUtil.Set(def, "_telegraphPrefab", ring);
            ContentUtil.Set(def, "_blastVfxPrefab", blast);
            EditorUtility.SetDirty(def);
        }

        private static string Attack(float mult, float windup, float active, float recovery, float knockback, float hitstop, bool heavy)
        {
            return "{\"_damageMultiplier\":" + F(mult) + ",\"_windup\":" + F(windup) + ",\"_activeTime\":" + F(active)
                + ",\"_recovery\":" + F(recovery) + ",\"_hitboxRadius\":0.1,\"_arcAngle\":360,\"_knockback\":" + F(knockback)
                + ",\"_lungeDistance\":0,\"_hitstopScale\":" + F(hitstop) + ",\"_isHeavy\":" + (heavy ? "true" : "false")
                + ",\"_swingArcDegrees\":0,\"_cameraShake\":0}";
        }

        private static string F(float v) => v.ToString("0.#####", CultureInfo.InvariantCulture);

        private static WeaponDefinition Weapon(string name, string json)
        {
            string path = WeaponDataDir + "/" + name + ".asset";
            var def = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(path);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<WeaponDefinition>();
                AssetDatabase.CreateAsset(def, path);
            }
            JsonUtility.FromJsonOverwrite(json, def);
            return def;
        }

        // ------------------------------------------------------------------ abilities

        private static void BuildAbilities(SpiritOrb spirit, PlayerProjectile bolt, PooledVfx slam, PooledVfx summon)
        {
            Ability("Ability_ShadowCloak", "shadow_cloak", "Gölge Örtüsü", 0, 18f, 3f, new Color32(150, 120, 220, 255), "eye", "{\"_speedBonus\":0.15,\"_firstHitMultiplier\":1.75,\"_cloakAlpha\":0.35}", null, null);
            Ability("Ability_WarCry", "war_cry", "Savaş Çığlığı", 1, 14f, 1.5f, new Color32(255, 150, 60, 255), "cry", "{\"_radius\":4,\"_damage\":5,\"_eliteDurationScale\":0.53}", null, slam);
            Ability("Ability_TimeWarp", "time_warp", "Zaman Kırılması", 2, 22f, 4f, new Color32(127, 216, 245, 255), "hourglass", "{\"_slowFactor\":0.5}", null, null);
            Ability("Ability_ShieldShard", "shield_shard", "Kalkan Kırığı", 3, 12f, 1.5f, new Color32(240, 240, 120, 255), "shield", "{\"_reflectMultiplier\":1.5}", null, null);
            Ability("Ability_SpiritCall", "spirit_call", "Ruh Çağrısı", 4, 25f, 8f, new Color32(110, 220, 255, 255), "spirit",
                "{\"_damage\":10,\"_summonCount\":1,\"_summonInterval\":0.8,\"_summonSpeed\":5,\"_summonRange\":8,\"_projectileSpeed\":12}", spirit, summon, bolt);
        }

        private static void Ability(string asset, string id, string title, int kind, float cooldown, float duration, Color32 color, string glyph,
            string extraJson, SpiritOrb orb, PooledVfx vfx, PlayerProjectile bolt = null)
        {
            string path = AbilityDataDir + "/" + asset + ".asset";
            var def = AssetDatabase.LoadAssetAtPath<AbilityDefinition>(path);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<AbilityDefinition>();
                AssetDatabase.CreateAsset(def, path);
            }
            JsonUtility.FromJsonOverwrite("{\"_id\":\"" + id + "\",\"_nameKey\":\"ability." + id + ".name\",\"_defaultName\":\"" + title
                + "\",\"_kind\":" + kind + ",\"_cooldown\":" + F(cooldown) + ",\"_duration\":" + F(duration) + "}", def);
            JsonUtility.FromJsonOverwrite(extraJson, def);
            ContentUtil.Set(def, "_icon", IconFactory.Ensure(AbilityIconDir, id, glyph, color));
            if (orb != null) ContentUtil.Set(def, "_summonPrefab", orb);
            if (bolt != null) ContentUtil.Set(def, "_projectilePrefab", bolt);
            if (vfx != null) ContentUtil.Set(def, "_activateVfx", vfx);
            EditorUtility.SetDirty(def);
        }

        // ------------------------------------------------------------------ prefabs and sprites

        private static PlayerProjectile BuildProjectile(string name, Sprite sprite, float radius, PooledVfx impact)
        {
            string path = ProjectileDir + "/" + name + ".prefab";
            var go = new GameObject(name);
            go.layer = GameLayers.Projectile;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = radius;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            ContentUtil.SetSorting(sr, SortingLayers.Projectiles, 0);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(UnlitMatPath);
            if (mat != null) sr.sharedMaterial = mat;
            var proj = go.AddComponent<PlayerProjectile>();
            ContentUtil.Set(proj, "_body", rb);
            ContentUtil.Set(proj, "_renderer", sr);
            if (impact != null) ContentUtil.Set(proj, "_impactVfx", impact);
            GameObject prefab = ContentUtil.SavePrefab(go, path);
            return prefab != null ? prefab.GetComponent<PlayerProjectile>() : null;
        }

        private static SpiritOrb BuildSpirit(Sprite sprite)
        {
            var go = new GameObject("SpiritOrb");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            ContentUtil.SetSorting(sr, SortingLayers.Projectiles, 1);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(UnlitMatPath);
            if (mat != null) sr.sharedMaterial = mat;
            go.AddComponent<SpiritOrb>();
            GameObject prefab = ContentUtil.SavePrefab(go, ProjectileDir + "/SpiritOrb.prefab");
            return prefab != null ? prefab.GetComponent<SpiritOrb>() : null;
        }

        private static Sprite EnsureOrbSprite(string path, Color32 body, Color32 core)
        {
            if (!System.IO.File.Exists(ArtIO.ToAbsolute(path)))
            {
                var canvas = new PixelCanvas(OrbSize, OrbSize);
                float c = OrbSize * 0.5f;
                canvas.FillEllipse(c, c, c, c, new Color32(body.r, body.g, body.b, 110));
                canvas.FillEllipse(c, c, c * 0.7f, c * 0.7f, body);
                canvas.FillEllipse(c, c, c * 0.35f, c * 0.35f, core);
                ContentUtil.WriteIfChanged(path, ContentUtil.EncodePng(canvas.Pixels, OrbSize, OrbSize));
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return FirstSprite(path);
        }

        private static Sprite CopySprite(string from, string to)
        {
            ContentUtil.EnsureFolder(System.IO.Path.GetDirectoryName(to));
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(to) == null)
            {
                if (!AssetDatabase.CopyAsset(from, to)) { ContentUtil.Fail("Could not copy " + from + " to " + to); return null; }
                AssetDatabase.ImportAsset(to, ImportAssetOptions.ForceSynchronousImport);
            }
            return FirstSprite(to);
        }

        private static Sprite FirstSprite(string path)
        {
            Sprite single = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (single != null) return single;
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is Sprite s) return s;
            ContentUtil.Fail("No sprite at " + path);
            return null;
        }

        private static T Load<T>(string path) where T : Component
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            T c = go != null ? go.GetComponent<T>() : null;
            if (c == null) Debug.LogWarning(LogTag + "Optional prefab missing: " + path + " (run Build Enemy Content first).");
            return c;
        }
    }
}
