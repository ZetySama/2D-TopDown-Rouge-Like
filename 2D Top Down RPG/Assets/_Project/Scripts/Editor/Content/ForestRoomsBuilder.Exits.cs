using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Exit architecture of <see cref="ForestRoomsBuilder"/>: a castle / ruin gate. North exits get one composed stone gate (two towers with
    /// torches and a lintel over a 3 tile opening; the opening is a dark floor, not a black hole); east/west exits get two stone piers.
    /// While locked the thorn barrier closes the opening at its inner edge; a rune pedestal carries the floating reward icon in front.
    /// The gate art is a plain sprite renderer: a PixelLab gate can replace it through <c>DoorView._gateSprite</c> (GateArt).
    /// </summary>
    public static partial class ForestRoomsBuilder
    {
        private const float GateTorchX = 2.1f;
        private const float GateTorchY = 1.1f;
        private const float PierTorchY = 1.6f;
        private const float PierCentreDepth = 1.5f;
        private const float PierHeight = 3f;
        private const float OpeningHalf = 1.5f;
        private const float GateFadeCentreY = 1.9f;
        private const float GateFadeHeight = 3.6f;
        private const float TorchLightY = 0.9f;
        private const float TorchLightRadius = 4.5f;
        private const float TorchLightIntensity = 0.9f;
        private const float PedestalDistance = 2f;
        private const float PedestalDropForSideExits = 0.45f;
        private const float IconAboveBase = 2.15f;
        private const float ExitLightHeight = 1.2f;
        private const int DustBurstCount = 14;

        private static readonly Color ExitLightColor = new Color(1f, 0.72f, 0.4f, 1f);
        private static readonly Color ThornColor = new Color(0.55f, 0.42f, 0.62f, 1f);
        private static Material _particleMat;

        // Thorn bush layout along the opening (offset along the opening, depth behind the gate's inner edge; > 0 so the towers overlap the bush ends). Sprite 0 = round bush, 1 = tall bush.
        private static readonly float[] SideThornY = { -1.5f, -0.8f, -0.2f, 0.4f, 0.8f };
        private static readonly float[] SideThornDepth = { 0.3f, 0.5f, 0.4f, 0.55f, 0.35f };

        private static readonly (float along, float depth, int sprite)[] ThornLayout =
        {
            (-1.0f, 0.04f, 0), (1.0f, 0.04f, 0), (0f, 0.06f, 1), (-0.5f, 0.45f, 0), (0.5f, 0.45f, 0)
        };

        private static DoorSocket MakeExit(Transform parent, DoorInfo info, string name, RewardIconSet icons, RoomSpec spec)
        {
            bool north = info.Side == DoorSide.North;
            Vector2 inward = info.Inward;
            Vector2 outward = -inward;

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
                sr.spriteSortPoint = SpriteSortPoint.Pivot;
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

            // Gate architecture: composed gate (north) or two piers (east/west), torches included.
            var flames = new List<SpriteRenderer>();
            SpriteRenderer gateArt = north ? BuildFrontGate(socketT, spec, flames) : BuildSidePiers(socketT, outward, spec, flames);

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
            if (north) ContentUtil.Set(view, "_gateRenderer", gateArt);
            ContentUtil.Set(view, "_blocker", blocker);
            ContentUtil.Set(view, "_trigger", trigger);
            ContentUtil.Set(socket, "_door", view);
            return socket;
        }

        /// <summary>Front gate: ONE composed sprite (towers + lintel) in its own sorting group, torches on the tower faces, see-through zone in the opening.</summary>
        private static SpriteRenderer BuildFrontGate(Transform socketT, RoomSpec spec, List<SpriteRenderer> flames)
        {
            Transform gate = Child(socketT, "Gate", Vector3.zero);
            AddGroup(gate.gameObject);
            Transform artT = Child(gate, "GateArt", Vector3.zero);
            SpriteRenderer art = AddRenderer(artT.gameObject, PropSprite("gate_front"));
            if (spec.PropTint != Color.white) art.color = spec.PropTint;
            flames.Add(MakeTorchMount(gate, "Flame_L", new Vector3(-GateTorchX, GateTorchY, 0f)));
            flames.Add(MakeTorchMount(gate, "Flame_R", new Vector3(GateTorchX, GateTorchY, 0f)));

            Transform zone = Child(socketT, "FadeZone", new Vector3(0f, GateFadeCentreY, 0f));
            zone.gameObject.layer = GameLayers.Interactable;
            var box = zone.gameObject.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(DoorWidth, GateFadeHeight);
            var fade = zone.gameObject.AddComponent<OverheadFade>();
            var all = new List<SpriteRenderer>(flames);
            ContentUtil.Set(fade, "_renderer", art);
            ContentUtil.Set(fade, "_extraRenderers", all.ToArray());
            ContentUtil.Set(fade, "_fadedAlpha", FadeAlpha);
            return art;
        }

        /// <summary>East/west exits: a stone pier above and below the opening (each its own sorting group), torch on each.</summary>
        private static SpriteRenderer BuildSidePiers(Transform socketT, Vector2 outward, RoomSpec spec, List<SpriteRenderer> flames)
        {
            float cx = outward.x * PierCentreDepth;
            SpriteRenderer first = null;
            for (int s = 0; s < 2; s++)
            {
                float baseY = s == 0 ? -OpeningHalf - PierHeight : OpeningHalf;
                Transform pier = Child(socketT, s == 0 ? "Pier_S" : "Pier_N", new Vector3(cx, baseY, 0f));
                AddGroup(pier.gameObject);
                Transform artT = Child(pier, "PierArt", Vector3.zero);
                SpriteRenderer art = AddRenderer(artT.gameObject, PropSprite("gate_pier"));
                if (spec.PropTint != Color.white) art.color = spec.PropTint;
                if (first == null) first = art;
                flames.Add(MakeTorchMount(pier, "Flame", new Vector3(0f, PierTorchY, 0f)));
            }
            return first;
        }

        /// <summary>Animated torch (cropped holder + flame frames) with a flickering warm light, drawn above its parent's stone.</summary>
        private static SpriteRenderer MakeTorchMount(Transform parent, string name, Vector3 localPos)
        {
            Transform mount = Child(parent, name, localPos);
            var list = new List<Sprite>();
            for (int i = 0; i < 6; i++) list.Add(PropSprite("prop_torch_" + i.ToString("00")));
            SpriteRenderer sr = AddRenderer(mount.gameObject, list.Count > 0 ? list[0] : null, SortingLayers.Entities, 1);
            var anim = mount.gameObject.AddComponent<PropFrameAnimator>();
            ContentUtil.Set(anim, "_renderer", sr);
            ContentUtil.Set(anim, "_frames", list.ToArray());
            ContentUtil.Set(anim, "_fps", 9f);
            AddLight(mount, "Light", new Vector3(0f, TorchLightY, 0f), FireColor, TorchLightRadius, TorchLightIntensity, true);
            return sr;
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
