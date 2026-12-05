using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace EmberWick.Roguelite.EditorTools
{
    internal enum PropKind
    {
        TreeA, TreeB, TreeC, TreeD, Bush, BushTall, RockS, RockM, RockL, Log, LogMoss, LogLong, StumpA, StumpB,
        Barrel, Crate, CrateS, Jar, Bucket, Sign, Grave, Skull, Bones, Pit, Bench, Table,
        Pillar, PillarTorch, PillarShort, PillarShortTorch, Pedestal, RuinWall, RuinWallEnd, Frame, Chest, CampFire, Torch
    }

    /// <summary>Prop prefab part of <see cref="ForestRoomsBuilder"/>: prefabs assembled from the cropped MysticWoods sprites (no legacy scripts).</summary>
    public static partial class ForestRoomsBuilder
    {
        private enum Col { None, Circle, Box }

        private struct Part
        {
            public string Sprite;
            public Vector2 Pos;
            public int Order;
            public Part(string sprite, float x, float y, int order = 0) { Sprite = sprite; Pos = new Vector2(x, y); Order = order; }
        }

        private static readonly Color FireColor = new Color(1f, 0.6f, 0.25f, 1f);
        private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.3f);
        private static readonly Color RuneColor = new Color(0.45f, 0.95f, 1f, 1f);
        private static readonly Dictionary<PropKind, GameObject> PropPrefabs = new Dictionary<PropKind, GameObject>();

        private const float ShadowWidth = 1.05f;
        private const float TreeTrunkRadius = 0.35f;
        private const float TreeTrunkY = 0.65f;
        private const float PillarBodyHeight = 2f;
        private const float PillarShortHeight = 1f;
        private const float PillarOverlap = 0.06f;
        private const float TorchMountHeight = 0.75f;

        private static string PropPrefabPath(string name) => PropPrefabDir + "/" + name + ".prefab";

        private static GameObject NewObject(string name)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, _scene);
            return go;
        }

        private static Sprite PropSprite(string name) => ContentUtil.LoadSprite(PropArt(name));

        private static void BuildProps()
        {
            ContentUtil.EnsureFolder(PropPrefabDir);
            PropPrefabs.Clear();
            MakeTree(PropKind.TreeA, "Tree_A", "prop_tree_a");
            MakeTree(PropKind.TreeB, "Tree_B", "prop_tree_b");
            MakeTree(PropKind.TreeC, "Tree_C", "prop_tree_c");
            MakeTree(PropKind.TreeD, "Tree_D", "prop_tree_d");
            MakeSimple(PropKind.Bush, "Bush", "prop_bush", Col.None, Vector2.zero, 0f, 0f);
            MakeSimple(PropKind.BushTall, "Bush_Tall", "prop_bush_tall", Col.None, Vector2.zero, 0f, 0f);
            MakeSimple(PropKind.RockS, "Rock_S", "prop_rock_a", Col.Circle, new Vector2(0.3f, 0f), 0.3f);
            MakeSimple(PropKind.RockM, "Rock_M", "prop_rock_b", Col.Circle, new Vector2(0.35f, 0f), 0.3f);
            MakeCompound(PropKind.RockL, "Rock_L", new[] { new Part("prop_rock_a", -0.55f, 0f), new Part("prop_rock_b", 0.5f, 0.05f), new Part("prop_rock_c", 0f, 0.4f) },
                Col.Box, new Vector2(2f, 0.9f), 0.45f, 0.3f);
            MakeSimple(PropKind.Log, "Log", "prop_log", Col.Box, new Vector2(1.5f, 0.4f), 0.3f);
            MakeSimple(PropKind.LogMoss, "Log_Moss", "prop_log_moss", Col.Box, new Vector2(1.5f, 0.4f), 0.3f);
            MakeSimple(PropKind.LogLong, "Log_Long", "prop_log_long", Col.Box, new Vector2(2.5f, 0.4f), 0.3f);
            MakeSimple(PropKind.StumpA, "Stump_A", "prop_stump_a", Col.Circle, new Vector2(0.3f, 0f), 0.3f);
            MakeSimple(PropKind.StumpB, "Stump_B", "prop_stump_b", Col.Circle, new Vector2(0.4f, 0f), 0.3f);
            MakeSimple(PropKind.Barrel, "Barrel", "prop_barrel", Col.Circle, new Vector2(0.35f, 0f), 0.4f);
            MakeSimple(PropKind.Crate, "Crate", "prop_crate", Col.Box, new Vector2(0.9f, 0.7f), 0.4f);
            MakeSimple(PropKind.CrateS, "Crate_S", "prop_crate_s", Col.Box, new Vector2(0.8f, 0.6f), 0.35f);
            MakeSimple(PropKind.Jar, "Jar", "prop_jar", Col.Circle, new Vector2(0.3f, 0f), 0.35f);
            MakeSimple(PropKind.Bucket, "Bucket", "prop_bucket", Col.Circle, new Vector2(0.3f, 0f), 0.3f);
            MakeSimple(PropKind.Sign, "Sign", "prop_sign", Col.Circle, new Vector2(0.25f, 0f), 0.3f);
            MakeSimple(PropKind.Grave, "Grave", "prop_grave", Col.Circle, new Vector2(0.3f, 0f), 0.35f);
            MakeSimple(PropKind.Skull, "Skull", "prop_skull", Col.None, Vector2.zero, 0f, 0.2f);
            MakeSimple(PropKind.Bones, "Bones", "prop_bones", Col.None, Vector2.zero, 0f, 0.2f);
            MakeSimple(PropKind.Pit, "Pit", "prop_pit", Col.None, Vector2.zero, 0f, 0f, true);
            MakeSimple(PropKind.Bench, "Bench", "prop_bench", Col.Box, new Vector2(1.8f, 0.5f), 0.3f);
            MakeSimple(PropKind.Table, "Table", "prop_table", Col.Box, new Vector2(1.9f, 0.6f), 0.35f);

            MakePillar(PropKind.Pillar, "Pillar", false, false);
            MakePillar(PropKind.PillarTorch, "Pillar_Torch", false, true);
            MakePillar(PropKind.PillarShort, "Pillar_Short", true, false);
            MakePillar(PropKind.PillarShortTorch, "Pillar_Short_Torch", true, true);
            MakeSimple(PropKind.Pedestal, "Rune_Pedestal", "prop_rock_b", Col.Circle, new Vector2(0.35f, 0f), 0.4f);
            MakeSimple(PropKind.RuinWall, "Ruin_Wall", "prop_ruinwall", Col.Box, new Vector2(2.9f, 0.9f), 0.45f, 0.18f);
            MakeSimple(PropKind.RuinWallEnd, "Ruin_Wall_End", "prop_ruinwall_end", Col.Box, new Vector2(0.9f, 0.9f), 0.45f, 0.18f);
            MakeSimple(PropKind.Frame, "Stone_Frame", "prop_frame", Col.Box, new Vector2(2.9f, 1.8f), 0.9f, 0f);
            MakeChest();
            MakeFire(PropKind.CampFire, "CampFire", "prop_campfire", 9, 10f, 0.6f, 5.5f, 1.1f);
            MakeFire(PropKind.Torch, "Torch", "prop_torch", 6, 9f, 1.0f, 4.5f, 0.9f);
        }

        private static SpriteRenderer AddRenderer(GameObject go, Sprite sprite, string layer = SortingLayers.Entities, int order = 0)
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            ContentUtil.SetSorting(sr, layer, order);
            return sr;
        }

        /// <summary>Fake contact shadow: the same sprite mirrored below the pivot, squashed and black at low alpha.</summary>
        private static void AddShadow(GameObject owner, Sprite sprite, float squash)
        {
            if (squash <= 0f || sprite == null) return;
            GameObject shadow = NewObject("Shadow");
            shadow.transform.SetParent(owner.transform, false);
            shadow.transform.localScale = new Vector3(ShadowWidth, squash, 1f);
            SpriteRenderer sr = AddRenderer(shadow, sprite, SortingLayers.Entities, -1);
            sr.flipY = true;
            sr.color = ShadowColor;
        }

        private static void AddCollider(GameObject go, Col col, Vector2 size, float centerY)
        {
            if (col == Col.Circle)
            {
                var c = go.AddComponent<CircleCollider2D>();
                c.radius = size.x;
                c.offset = new Vector2(0f, centerY);
            }
            else if (col == Col.Box)
            {
                var b = go.AddComponent<BoxCollider2D>();
                b.size = size;
                b.offset = new Vector2(0f, centerY);
            }
        }

        private static void MakeTree(PropKind kind, string name, string spriteName)
        {
            GameObject go = NewObject(name);
            go.layer = GameLayers.Walls;
            SpriteRenderer sr = AddRenderer(go, PropSprite(spriteName));
            var trunk = go.AddComponent<CircleCollider2D>();
            trunk.radius = TreeTrunkRadius;
            trunk.offset = new Vector2(0f, TreeTrunkY);

            GameObject canopy = NewObject("Canopy");
            canopy.transform.SetParent(go.transform, false);
            canopy.layer = GameLayers.Interactable;
            var box = canopy.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.offset = new Vector2(0f, 2.6f);
            box.size = new Vector2(2.6f, 2.4f);
            var fade = canopy.AddComponent<OverheadFade>();
            ContentUtil.Set(fade, "_renderer", sr);
            Save(kind, go, name);
        }

        private static void MakeSimple(PropKind kind, string name, string spriteName, Col col, Vector2 size, float centerY, float shadow = 0.3f, bool flat = false)
        {
            GameObject go = NewObject(name);
            go.layer = col == Col.None ? GameLayers.Default : GameLayers.Walls;
            Sprite sprite = PropSprite(spriteName);
            if (flat) AddRenderer(go, sprite, SortingLayers.GroundDetail, 4);
            else AddRenderer(go, sprite);
            AddCollider(go, col, size, centerY);
            if (!flat) AddShadow(go, sprite, shadow);
            Save(kind, go, name);
        }

        private static void MakeCompound(PropKind kind, string name, Part[] parts, Col col, Vector2 size, float centerY, float shadow)
        {
            GameObject go = NewObject(name);
            go.layer = GameLayers.Walls;
            for (int i = 0; i < parts.Length; i++)
            {
                GameObject part = NewObject("Part_" + i);
                part.transform.SetParent(go.transform, false);
                part.transform.localPosition = new Vector3(parts[i].Pos.x, parts[i].Pos.y, 0f);
                Sprite sprite = PropSprite(parts[i].Sprite);
                AddRenderer(part, sprite, SortingLayers.Entities, parts[i].Order);
                AddShadow(part, sprite, shadow);
            }
            AddCollider(go, col, size, centerY);
            Save(kind, go, name);
        }

        /// <summary>Ruin pillar: stone body with a cap on top; the torch variant carries an animated flame (the light is placed by the exit).</summary>
        private static void MakePillar(PropKind kind, string name, bool shortBody, bool torch)
        {
            GameObject go = NewObject(name);
            go.layer = GameLayers.Walls;
            float bodyHeight = shortBody ? PillarShortHeight : PillarBodyHeight;
            Sprite body = PropSprite(shortBody ? "prop_pillar_body_s" : "prop_pillar_body");
            AddRenderer(go, body);
            AddShadow(go, body, 0.2f);
            GameObject cap = NewObject("Cap");
            cap.transform.SetParent(go.transform, false);
            cap.transform.localPosition = new Vector3(0f, bodyHeight - PillarOverlap, 0f);
            AddRenderer(cap, PropSprite("prop_pillar_cap"));
            AddCollider(go, Col.Box, new Vector2(0.9f, 0.6f), 0.3f);
            if (torch)
            {
                GameObject flame = NewObject("Flame");
                flame.transform.SetParent(go.transform, false);
                flame.transform.localPosition = new Vector3(0f, TorchMountHeight, 0f);
                var list = new List<Sprite>();
                for (int i = 0; i < 6; i++) list.Add(PropSprite("prop_torch_" + i.ToString("00")));
                SpriteRenderer sr = AddRenderer(flame, list.Count > 0 ? list[0] : null, SortingLayers.Entities, 1);
                var anim = flame.AddComponent<PropFrameAnimator>();
                ContentUtil.Set(anim, "_renderer", sr);
                ContentUtil.Set(anim, "_frames", list.ToArray());
                ContentUtil.Set(anim, "_fps", 9f);
            }
            Save(kind, go, name);
        }

        private static void MakeChest()
        {
            GameObject go = NewObject("Chest");
            go.layer = GameLayers.Walls;
            var list = new List<Sprite>();
            for (int i = 0; i < 5; i++) list.Add(PropSprite("prop_chest_" + i.ToString("00")));
            SpriteRenderer sr = AddRenderer(go, list.Count > 0 ? list[0] : null);
            AddCollider(go, Col.Box, new Vector2(1.6f, 0.8f), 0.4f);
            AddShadow(go, list.Count > 0 ? list[0] : null, 0.3f);
            var anim = go.AddComponent<PropFrameAnimator>();
            ContentUtil.Set(anim, "_renderer", sr);
            ContentUtil.Set(anim, "_frames", list.ToArray());
            ContentUtil.Set(anim, "_fps", 3f);
            AddLight(go.transform, "Glow", new Vector3(0f, 0.8f, 0f), new Color(1f, 0.82f, 0.4f, 1f), 2.6f, 0.55f, false);
            Save(PropKind.Chest, go, "Chest");
        }

        private static void MakeFire(PropKind kind, string name, string frameBase, int frames, float fps, float lightY, float radius, float intensity)
        {
            GameObject go = NewObject(name);
            go.layer = kind == PropKind.CampFire ? GameLayers.Walls : GameLayers.Default;
            var list = new List<Sprite>();
            for (int i = 0; i < frames; i++) list.Add(PropSprite(frameBase + "_" + i.ToString("00")));
            SpriteRenderer sr = AddRenderer(go, list.Count > 0 ? list[0] : null);
            if (kind == PropKind.CampFire) AddCollider(go, Col.Circle, new Vector2(0.4f, 0f), 0.4f);
            var anim = go.AddComponent<PropFrameAnimator>();
            ContentUtil.Set(anim, "_renderer", sr);
            ContentUtil.Set(anim, "_frames", list.ToArray());
            ContentUtil.Set(anim, "_fps", fps);
            AddLight(go.transform, "Light", new Vector3(0f, lightY, 0f), FireColor, radius, intensity, true);
            Save(kind, go, name);
        }

        /// <summary>Adds a point Light2D child (optionally flickering). Returns the light.</summary>
        private static Light2D AddLight(Transform parent, string name, Vector3 localPos, Color color, float radius, float intensity, bool flicker)
        {
            GameObject lightGo = NewObject(name);
            lightGo.transform.SetParent(parent, false);
            lightGo.transform.localPosition = localPos;
            var light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightOuterRadius = radius;
            light.pointLightInnerRadius = 0.3f;
            light.shadowsEnabled = false;
            if (flicker)
            {
                var f = lightGo.AddComponent<LightFlicker>();
                ContentUtil.Set(f, "_light", light);
            }
            return light;
        }

        private static void Save(PropKind kind, GameObject go, string name)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PropPrefabPath(name));
            Object.DestroyImmediate(go);
            if (prefab == null) { Fail("Could not save prop prefab " + name); return; }
            PropPrefabs[kind] = prefab;
        }
    }
}
