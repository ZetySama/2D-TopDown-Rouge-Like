using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Exit architecture of <see cref="ForestRoomsBuilder"/>: a 3 tile opening in the tree line flanked by two ruin pillars with torches,
    /// closed by a thorn bush barrier (DoorView), with a rune pedestal carrying the floating reward icon in front. No door sprite exists.
    /// </summary>
    public static partial class ForestRoomsBuilder
    {
        private const float PillarSideOffset = 2f;
        private const float PillarDepthOffset = 0.15f;
        private const float PedestalDistance = 2f;
        private const float PedestalDropForSideExits = 0.45f;
        private const float IconAboveBase = 2.15f;
        private const float ExitLightHeight = 1.2f;
        private const int DustBurstCount = 14;

        private static readonly Color ExitLightColor = new Color(1f, 0.72f, 0.4f, 1f);
        private static readonly Color ThornColor = new Color(0.55f, 0.42f, 0.62f, 1f);
        private static Material _particleMat;

        // Thorn bush layout along the opening (offset along the opening, base height/depth). Sprite 0 = round bush, 1 = tall bush.
        private static readonly float[] SideThornY = { -1.5f, -0.8f, -0.2f, 0.4f, 0.8f };
        private static readonly float[] SideThornDepth = { 0.3f, 0.5f, 0.4f, 0.55f, 0.35f };

        private static readonly (float along, float depth, int sprite)[] ThornLayout =
        {
            (-1.0f, 0.00f, 0), (1.0f, 0.00f, 0), (0f, 0.02f, 1), (-0.5f, 0.45f, 0), (0.5f, 0.45f, 0)
        };

        private static DoorSocket MakeExit(Transform parent, DoorInfo info, string name, RewardIconSet icons, RoomSpec spec)
        {
            bool north = info.Side == DoorSide.North;
            Vector2 inward = info.Inward;
            Vector2 outward = -inward;
            var along = new Vector2(-inward.y, inward.x); // direction along the opening

            Transform socketT = Child(parent, name, new Vector3(info.Socket.x, info.Socket.y, 0f));
            var socket = socketT.gameObject.AddComponent<DoorSocket>();
            Transform viewT = Child(socketT, "DoorView", Vector3.zero);
            viewT.gameObject.layer = GameLayers.Walls;
            var view = viewT.gameObject.AddComponent<DoorView>();

            // Thorn barrier.
            Sprite bush = PropSprite("prop_bush"), tall = PropSprite("prop_bush_tall");
            Transform barrier = Child(viewT, "ThornBarrier", Vector3.zero);
            var thorns = new List<SpriteRenderer>();
            for (int i = 0; i < ThornLayout.Length; i++)
            {
                Vector2 pos = north
                    ? new Vector2(ThornLayout[i].along, ThornLayout[i].depth)
                    : new Vector2(SideThornDepth[i] * outward.x, SideThornY[i]);
                Transform t = Child(barrier, "Thorn_" + i, new Vector3(pos.x, pos.y, 0f));
                SpriteRenderer sr = t.gameObject.AddComponent<SpriteRenderer>();
                sr.sprite = ThornLayout[i].sprite == 0 ? bush : tall;
                sr.color = ThornColor;
                sr.flipX = i % 2 == 1;
                ContentUtil.SetSorting(sr, SortingLayers.Entities, 0);
                thorns.Add(sr);
            }

            // Blocker + trigger (same object, like the old door).
            var blocker = viewT.gameObject.AddComponent<BoxCollider2D>();
            blocker.size = north ? new Vector2(DoorWidth, 1f) : new Vector2(1f, DoorWidth);
            blocker.offset = outward * 0.5f;
            var trigger = viewT.gameObject.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(DoorWidth, DoorWidth);
            trigger.offset = outward * 1.5f;

            // Pillars with torches.
            PropKind pillarKind = north ? PropKind.PillarTorch : PropKind.PillarShortTorch;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 pos = outward * PillarDepthOffset + along * (PillarSideOffset * s);
                if (!PropPrefabs.TryGetValue(pillarKind, out GameObject pillarPrefab) || pillarPrefab == null) continue;
                var pillar = (GameObject)PrefabUtility.InstantiatePrefab(pillarPrefab, socketT);
                pillar.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                pillar.name = "Pillar_" + (s < 0 ? "A" : "B");
                if (spec.PropTint != Color.white) TintAll(pillar, spec.PropTint);
            }

            // Warm light between the torches (only lit for exits that lead somewhere; DoorView toggles it).
            Light2D exitLight = AddLight(socketT, "ExitLight", new Vector3(outward.x * 0.8f, outward.y * 0.8f + ExitLightHeight, 0f), ExitLightColor, 4.8f, 0.9f, true);

            // Rune pedestal in front of the opening + floating reward icon + soft rune glow.
            Vector2 pedPos = inward * PedestalDistance + (north ? Vector2.zero : new Vector2(0f, -PedestalDropForSideExits));
            Transform pedestalT = Child(socketT, "RunePedestal", new Vector3(pedPos.x, pedPos.y, 0f));
            if (PropPrefabs.TryGetValue(PropKind.Pedestal, out GameObject pedPrefab) && pedPrefab != null)
            {
                var ped = (GameObject)PrefabUtility.InstantiatePrefab(pedPrefab, pedestalT);
                ped.transform.localPosition = Vector3.zero;
                if (spec.PropTint != Color.white) TintAll(ped, spec.PropTint);
            }
            AddLight(pedestalT, "RuneGlow", new Vector3(0f, 1f, 0f), RuneColor, 2f, 0.7f, true);

            Transform iconT = Child(socketT, "RewardIcon", new Vector3(pedPos.x, pedPos.y + IconAboveBase, 0f));
            var icon = iconT.gameObject.AddComponent<SpriteRenderer>();
            ContentUtil.SetSorting(icon, SortingLayers.Vfx, 1);

            ParticleSystem dust = MakeDust(socketT, outward * 0.8f, north);

            ContentUtil.Set(view, "_iconRenderer", icon);
            ContentUtil.Set(view, "_icons", icons);
            ContentUtil.Set(view, "_barrierSprites", thorns.ToArray());
            ContentUtil.Set(view, "_barrierColor", ThornColor);
            ContentUtil.Set(view, "_dust", dust);
            ContentUtil.Set(view, "_pedestal", pedestalT.gameObject);
            ContentUtil.Set(view, "_exitLight", exitLight);
            ContentUtil.Set(view, "_blocker", blocker);
            ContentUtil.Set(view, "_trigger", trigger);
            ContentUtil.Set(socket, "_door", view);
            return socket;
        }

        private static void TintAll(GameObject go, Color tint)
        {
            foreach (SpriteRenderer sr in go.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.gameObject.name == "Shadow" || sr.gameObject.name == "Flame") continue;
                sr.color = tint;
            }
        }

        /// <summary>One-shot dust puff played by DoorView when the thorns grow or shrink.</summary>
        private static ParticleSystem MakeDust(Transform parent, Vector2 localPos, bool north)
        {
            GameObject go = NewObject("Dust");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = _particleMat;
            ContentUtil.SetSorting(r, SortingLayers.Vfx, 3);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.78f, 0.7f, 0.55f, 0.85f), new Color(0.55f, 0.65f, 0.4f, 0.85f));
            main.gravityModifier = -0.05f;
            main.maxParticles = 40;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)DustBurstCount) });
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = north ? new Vector3(DoorWidth, 0.3f, 0.1f) : new Vector3(0.3f, DoorWidth, 0.1f);
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            return ps;
        }
    }
}
