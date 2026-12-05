using System.Collections.Generic;
using EmberWick.Roguelite.Gameplay;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Room table of <see cref="ForestRoomsBuilder"/>: every room is a hand-composed level (focal point, raised blocks, paths, prop
    /// clusters, lights). World coordinates: cell (0,0) is the room centre, so its centre point is (0.5f, 0.5f).
    /// </summary>
    public static partial class ForestRoomsBuilder
    {
        // Enemy asset names (Data/Enemies/Enemy_<name>.asset and Prefabs/Enemies/Enemy_<name>.prefab).
        private const string Wolf = "BlackWolf", Thrower = "BoneThrower", Golem = "StoneGolem", FlameSkull = "FlameSkull";
        private const string Witch = "WitchDoctor", RatId = "Rat", BoarId = "Boar";

        private static readonly Color WarmLight = new Color(1f, 0.72f, 0.4f, 1f);
        private static readonly Color RuneLight = new Color(0.5f, 0.92f, 1f, 1f);
        private static readonly Color CoolLight = new Color(0.55f, 0.78f, 1f, 1f);
        private static readonly Color RootLight = new Color(0.55f, 1f, 0.55f, 1f);
        private static readonly Color GoldLight = new Color(1f, 0.85f, 0.45f, 1f);

        private static DoorSpec[] ThreeDoors()
        {
            const int along = -1; // columns/rows -1..1: centred on cell 0
            return new[] { new DoorSpec(DoorSide.North, along), new DoorSpec(DoorSide.East, along), new DoorSpec(DoorSide.West, along) };
        }

        private static PathSpec[] HubPaths(Vector2 hub) => new[] { new PathSpec(0, hub), new PathSpec(1, hub), new PathSpec(2, hub) };

        private static WaveGroup G(string id, int n, bool elite = false) => new WaveGroup(id, n, elite);

        private static PropPlacement P(PropKind kind, float x, float y, bool flip = false) => new PropPlacement(kind, x, y, flip);

        private static MarkerSpec M(string name, float x, float y) => new MarkerSpec(name, x, y);

        private static LightSpec L(float x, float y, Color color, float radius, float intensity, bool flicker = true) => new LightSpec(x, y, color, radius, intensity, flicker);

        private static RoomSpec[] BuildSpecs()
        {
            return new[] { BuildStart(), BuildCombat1(), BuildCombat2(), BuildCombat3(), BuildCombat4(), BuildElite(), BuildTreasure(), BuildFountain(), BuildShop(), BuildBoss() };
        }

        // ------------------------------------------------------------------ Start: camp / hub

        /// <summary>Sakin kamp (Hub): campfire clearing with log seats, two NPC spots, the power altar and a ramp between two cliff buttresses up to the north castle gate = dungeon entrance.</summary>
        private static RoomSpec BuildStart()
        {
            var s = new RoomSpec
            {
                Name = "Room_Forest_Start", Type = RoomType.Start, MinX = -13, MaxX = 13, MinY = -8, MaxY = 8,
                Shape = (x, y) => Oval(x, y, 13.4f, 8.6f),
                Holes = new[] { new RectInt(-13, 3, 10, 6), new RectInt(4, 3, 10, 6) },
                Doors = ThreeDoors(), PlayerSpawn = new Vector2Int(0, -5), Reward = new Vector2Int(0, -2),
                Paths = HubPaths(new Vector2(0.5f, 0.5f)),
                StoneDisks = new[] { new Vector3(0.5f, 0.5f, 3.3f) },
                Pools = new[] { new RectInt(7, -6, 3, 2) },
                Roughness = 0.4f, Clusters = 4, PlateauTrees = 60, DecorChance = 0.11f,
                Themes = new[] { ClusterTheme.Forest, ClusterTheme.Rocks },
                GroundTint = new Color(1f, 0.97f, 0.9f), WallTint = new Color(0.92f, 0.96f, 0.9f),
                Extras = new[]
                {
                    // Campfire and log seats.
                    P(PropKind.CampFire, 0.5f, 0f), P(PropKind.Log, -2.3f, 0.7f), P(PropKind.LogMoss, 3.3f, 0.7f, true), P(PropKind.Log, 0.5f, -2.4f),
                    // Power altar nook under the west buttress.
                    P(PropKind.Pedestal, -6.5f, 1.1f), P(PropKind.PillarTorch, -8.5f, 1.4f), P(PropKind.PillarTorch, -4.5f, 1.4f),
                    // Abandoned camp (south-west) and woodcutter corner (east).
                    P(PropKind.Barrel, -10.2f, -4.3f), P(PropKind.Crate, -9f, -4.1f), P(PropKind.CrateS, -9.9f, -3.2f), P(PropKind.Bench, -7.4f, -5.6f), P(PropKind.Bucket, -8.4f, -3.1f),
                    P(PropKind.StumpB, 10.8f, 0.8f), P(PropKind.LogLong, 9.4f, -1.2f), P(PropKind.Log, 11.4f, -2.6f, true), P(PropKind.Sign, 3.4f, 2.4f)
                },
                Lights = new[] { L(-6.5f, 2.4f, new Color(1f, 0.55f, 0.2f), 3.4f, 0.8f), L(-6.5f, 1.6f, RuneLight, 1.8f, 0.5f) },
                Markers = new[]
                {
                    M("CampFireSpot", 0.5f, 0f), M("NpcSpot_A", -3.8f, -1.8f), M("NpcSpot_B", 4.8f, -1.8f),
                    M("AltarSpot", -6.5f, 1.4f), M("RunGateSpot", 0.5f, 9f) // mouth of the north castle gate (FlowScenesBuilder prefers the DoorSocket)
                }
            };
            return s;
        }

        // ------------------------------------------------------------------ Combat 01: meadow + terraces

        /// <summary>Çayır ve kademe: open meadow with two cliff terraces in the north corners and an old stone ring.</summary>
        private static RoomSpec BuildCombat1()
        {
            return new RoomSpec
            {
                Name = "Room_Forest_Combat_01", Type = RoomType.Combat, MinX = -14, MaxX = 14, MinY = -8, MaxY = 8,
                Shape = (x, y) => RoundBox(x, y, -14, 14, -8, 8, 4),
                Holes = new[] { new RectInt(-14, 3, 7, 6), new RectInt(8, 2, 7, 7), new RectInt(9, -8, 6, 3) },
                Doors = ThreeDoors(), PlayerSpawn = new Vector2Int(0, -6), Reward = new Vector2Int(0, 0),
                Paths = HubPaths(new Vector2(0.5f, -1f)),
                StoneDisks = new[] { new Vector3(-5.5f, 4.6f, 2.5f) },
                Roughness = 0.5f, Clusters = 6, PlateauTrees = 55, DecorChance = 0.13f, MaxDepth = 3, Weight = 1.5f,
                Themes = new[] { ClusterTheme.Forest, ClusterTheme.Rocks, ClusterTheme.Wood },
                Extras = new[]
                {
                    P(PropKind.Pedestal, -5.5f, 4.3f), P(PropKind.PillarShort, -7.8f, 3.9f), P(PropKind.PillarShort, -3.2f, 3.9f, true),
                    P(PropKind.RuinWall, -5.5f, 6.5f), P(PropKind.Skull, -6.3f, 3.2f), P(PropKind.Bush, -3.4f, 5.6f)
                },
                Lights = new[] { L(-5.5f, 5.2f, RuneLight, 3.4f, 0.7f) },
                Waves = new[] { new[] { G(Wolf, 2) }, new[] { G(Wolf, 3) } }
            };
        }

        // ------------------------------------------------------------------ Combat 02: lake + ford

        /// <summary>Göl ve geçit: northern lake crossed by a stepping-stone ford framed by two torch pillars; the fight is on the south shore.</summary>
        private static RoomSpec BuildCombat2()
        {
            return new RoomSpec
            {
                Name = "Room_Forest_Combat_02", Type = RoomType.Combat, MinX = -14, MaxX = 14, MinY = -8, MaxY = 8,
                Shape = (x, y) => RoundBox(x, y, -14, 14, -8, 8, 4),
                Holes = new[] { new RectInt(9, 4, 6, 5), new RectInt(-14, 4, 5, 5) },
                Doors = ThreeDoors(), PlayerSpawn = new Vector2Int(0, -6), Reward = new Vector2Int(0, -3),
                Lake = new Vector4(0.5f, 3.7f, 7f, 3.2f),
                Fords = new[] { new RectInt(-1, 0, 3, 8) },
                Paths = new[]
                {
                    new PathSpec(0, new Vector2(0.5f, -0.8f)), new PathSpec(1, new Vector2(0.5f, -2f)), new PathSpec(2, new Vector2(0.5f, -2f))
                },
                Roughness = 0.5f, Clusters = 6, PlateauTrees = 55, DecorChance = 0.1f, MinDepth = 1,
                ArenaHalf = new Vector2Int(6, 3),
                Themes = new[] { ClusterTheme.Forest, ClusterTheme.Rocks, ClusterTheme.Wood },
                Extras = new[]
                {
                    P(PropKind.PillarTorch, -2f, -0.6f), P(PropKind.PillarTorch, 3f, -0.6f), P(PropKind.RockM, -3.4f, -0.2f), P(PropKind.RockS, 4.4f, -0.3f),
                    P(PropKind.LogMoss, -9.5f, 2.2f), P(PropKind.StumpA, -10.6f, 1.2f, true), P(PropKind.RockL, 10.5f, 1.6f)
                },
                Lights = new[] { L(0.5f, 0.4f, WarmLight, 4.2f, 0.8f) },
                Waves = new[]
                {
                    new[] { G(RatId, 3), G(Thrower, 1) },
                    new[] { G(RatId, 2), G(Thrower, 1), G(FlameSkull, 1) }
                }
            };
        }

        // ------------------------------------------------------------------ Combat 03: dense tree corridor

        /// <summary>Sık ağaç koridoru: wide, low room with zig-zag cliff blocks, tree rings and a woodcutter corner.</summary>
        private static RoomSpec BuildCombat3()
        {
            return new RoomSpec
            {
                Name = "Room_Forest_Combat_03", Type = RoomType.Combat, MinX = -15, MaxX = 15, MinY = -6, MaxY = 6,
                Shape = (x, y) => RoundBox(x, y, -15, 15, -6, 6, 2),
                Holes = new[] { new RectInt(-12, 3, 7, 4), new RectInt(7, 3, 7, 4), new RectInt(4, -6, 8, 3), new RectInt(-10, -6, 7, 3) },
                Doors = ThreeDoors(), PlayerSpawn = new Vector2Int(0, -3), Reward = new Vector2Int(0, 0),
                Paths = HubPaths(new Vector2(0.5f, 0.5f)),
                ObstacleClusters = new[] { new Vector3(-2.5f, 4.3f, 3f), new Vector3(3.5f, -3.9f, 3f) },
                Roughness = 0.7f, Clusters = 6, PlateauTrees = 85, DecorChance = 0.1f, MinDepth = 1,
                ArenaHalf = new Vector2Int(6, 3),
                Themes = new[] { ClusterTheme.Forest, ClusterTheme.Wood, ClusterTheme.Rocks },
                WallTint = new Color(0.88f, 0.95f, 0.86f),
                Extras = new[]
                {
                    P(PropKind.StumpB, -13.2f, -3f), P(PropKind.LogLong, -11.8f, -2.2f), P(PropKind.Log, -12.6f, -4.4f, true),
                    P(PropKind.Bucket, -10.6f, -3.3f), P(PropKind.Sign, -9.6f, -1.3f)
                },
                Lights = new[] { L(-11.5f, -1.8f, WarmLight, 4f, 0.8f), L(8f, 0.4f, WarmLight, 3.6f, 0.55f) },
                Waves = new[]
                {
                    new[] { G(BoarId, 1), G(RatId, 2) },
                    new[] { G(FlameSkull, 2), G(Thrower, 1) },
                    new[] { G(Witch, 1), G(RatId, 2) }
                }
            };
        }

        // ------------------------------------------------------------------ Combat 04: ruin courtyard

        /// <summary>Harabe avlusu: cross-shaped cobblestone courtyard, broken pillars, ruin wall stubs and torches.</summary>
        private static RoomSpec BuildCombat4()
        {
            return new RoomSpec
            {
                Name = "Room_Forest_Combat_04", Type = RoomType.Combat, MinX = -14, MaxX = 14, MinY = -8, MaxY = 8,
                Shape = (x, y) => RoundBox(x, y, -14, 14, -8, 8, 3),
                Holes = new[] { new RectInt(-14, 5, 5, 4), new RectInt(10, 5, 5, 4) },
                Doors = ThreeDoors(), PlayerSpawn = new Vector2Int(0, -6), Reward = new Vector2Int(0, 0),
                Paths = HubPaths(new Vector2(0.5f, 0.5f)),
                Stone = new[] { new RectInt(-9, -4, 19, 9), new RectInt(-6, 5, 13, 2), new RectInt(-6, -6, 13, 2) },
                Roughness = 0.45f, Clusters = 5, PlateauTrees = 55, DecorChance = 0.1f, MinDepth = 2,
                Themes = new[] { ClusterTheme.Ruin, ClusterTheme.Forest, ClusterTheme.Rocks },
                Extras = new[]
                {
                    P(PropKind.Pillar, -9.5f, 4.9f), P(PropKind.PillarShort, 10.5f, 4.9f), P(PropKind.PillarShort, -9.5f, -4.3f), P(PropKind.Pillar, 10.5f, -4.3f),
                    P(PropKind.RuinWall, -6.5f, 6.6f), P(PropKind.RuinWall, 7.5f, 6.6f), P(PropKind.RuinWallEnd, -4.4f, 6.6f),
                    P(PropKind.PillarTorch, -3.2f, 6.8f), P(PropKind.PillarTorch, 4.2f, 6.8f),
                    P(PropKind.Pedestal, 12.3f, -2.4f), P(PropKind.Bones, 11.2f, -3.2f), P(PropKind.Skull, 13f, -1.8f)
                },
                Lights = new[] { L(-3.2f, 6.6f, WarmLight, 4f, 0.8f), L(4.2f, 6.6f, WarmLight, 4f, 0.8f) },
                Waves = new[]
                {
                    new[] { G(Wolf, 2), G(Thrower, 1) },
                    new[] { G(Witch, 1), G(RatId, 3) },
                    new[] { G(FlameSkull, 2), G(Wolf, 1) }
                }
            };
        }

        // ------------------------------------------------------------------ Elite: graveyard

        /// <summary>Mezarlık: darker, cooler palette; gravestone fields in the corners, a crypt wall in the north-east, blue ghost lights.</summary>
        private static RoomSpec BuildElite()
        {
            return new RoomSpec
            {
                Name = "Room_Forest_Elite_01", Type = RoomType.Elite, MinX = -13, MaxX = 13, MinY = -8, MaxY = 8,
                Shape = (x, y) => RoundBox(x, y, -13, 13, -8, 8, 5),
                Holes = new[] { new RectInt(-13, 4, 6, 5), new RectInt(8, 4, 6, 5) },
                Doors = ThreeDoors(), PlayerSpawn = new Vector2Int(0, -6), Reward = new Vector2Int(0, 0),
                Paths = HubPaths(new Vector2(0.5f, 0.5f)),
                Roughness = 0.6f, Clusters = 5, PlateauTrees = 55, DecorChance = 0.05f, MinDepth = 3, EliteRoom = true, MaxAlive = 6,
                Themes = new[] { ClusterTheme.Grave, ClusterTheme.Rocks },
                GroundTint = new Color(0.74f, 0.8f, 0.88f), WallTint = new Color(0.7f, 0.78f, 0.86f), PropTint = new Color(0.86f, 0.9f, 0.98f),
                Extras = new[]
                {
                    // West graveyard.
                    P(PropKind.Grave, -11.5f, 2.4f), P(PropKind.Grave, -9.7f, 2.8f), P(PropKind.Grave, -8f, 2.4f, true), P(PropKind.Skull, -10.6f, 1.6f),
                    P(PropKind.Grave, -11.4f, -3.3f), P(PropKind.Grave, -9.6f, -3.7f), P(PropKind.Grave, -7.9f, -3.2f, true), P(PropKind.Bones, -10.4f, -4.5f),
                    // Crypt wall north-east.
                    P(PropKind.RuinWall, 10.5f, 2.7f), P(PropKind.Pedestal, 10.5f, 1.5f), P(PropKind.Skull, 11.6f, 1.0f),
                    P(PropKind.PillarTorch, 8.2f, 2.2f), P(PropKind.PillarTorch, 12.8f, 2.2f),
                    // South-east graves.
                    P(PropKind.Grave, 10.5f, -3.3f), P(PropKind.Grave, 8.9f, -3.7f, true), P(PropKind.Grave, 11.8f, -4.5f), P(PropKind.Skull, 9.8f, -4.6f)
                },
                Lights = new[] { L(10.5f, 3f, CoolLight, 4.2f, 0.75f), L(-10f, 3.4f, CoolLight, 4f, 0.65f), L(-9.5f, -3.5f, CoolLight, 3.4f, 0.5f) },
                Waves = new[]
                {
                    new[] { G(Golem, 1, true), G(RatId, 2) },
                    new[] { G(Witch, 1), G(BoarId, 1) },
                    new[] { G(BoarId, 1), G(Witch, 1), G(RatId, 2) }
                }
            };
        }

        // ------------------------------------------------------------------ Treasure: small ruin chamber

        /// <summary>Küçük harabe odası: paved chamber with ruin wall stubs, torch pillars and the animated chest as the focal point.</summary>
        private static RoomSpec BuildTreasure()
        {
            return new RoomSpec
            {
                Name = "Room_Forest_Treasure_01", Type = RoomType.Treasure, MinX = -11, MaxX = 11, MinY = -7, MaxY = 7,
                Shape = (x, y) => RoundBox(x, y, -11, 11, -7, 7, 4),
                Holes = new[] { new RectInt(-11, 4, 5, 4), new RectInt(7, 4, 5, 4) },
                Doors = ThreeDoors(), PlayerSpawn = new Vector2Int(0, -5), Reward = new Vector2Int(0, 0),
                Paths = HubPaths(new Vector2(0.5f, 0.5f)),
                Stone = new[] { new RectInt(-7, -3, 15, 9) },
                Roughness = 0.45f, Clusters = 4, PlateauTrees = 45, DecorChance = 0.07f, ArenaHalf = new Vector2Int(5, 3),
                Themes = new[] { ClusterTheme.Ruin, ClusterTheme.Rocks },
                Extras = new[]
                {
                    P(PropKind.Chest, 0.5f, 3.2f), P(PropKind.PillarTorch, -2.4f, 3.6f), P(PropKind.PillarTorch, 3.4f, 3.6f),
                    P(PropKind.RuinWall, -5.8f, 5.3f), P(PropKind.RuinWall, 6.8f, 5.3f), P(PropKind.Bones, -4.5f, 2.2f), P(PropKind.Skull, 5.4f, 1.8f),
                    P(PropKind.Jar, -6.6f, -2.4f), P(PropKind.Jar, 7.6f, -2.6f)
                },
                Lights = new[] { L(0.5f, 4.2f, GoldLight, 4.6f, 0.85f, false) }
            };
        }

        // ------------------------------------------------------------------ Fountain: old well

        /// <summary>Eski çeşme: stone well frame with a still pool at the north-centre, cobbled plaza, benches and torch pillars.</summary>
        private static RoomSpec BuildFountain()
        {
            return new RoomSpec
            {
                Name = "Room_Forest_Fountain_01", Type = RoomType.Fountain, MinX = -11, MaxX = 11, MinY = -7, MaxY = 7,
                Shape = (x, y) => RoundBox(x, y, -11, 11, -7, 7, 4),
                Holes = new[] { new RectInt(-11, 4, 4, 4), new RectInt(8, 4, 4, 4) },
                Doors = ThreeDoors(), PlayerSpawn = new Vector2Int(0, -5), Reward = new Vector2Int(0, -2),
                Pools = new[] { new RectInt(0, 2, 2, 2) },
                StoneDisks = new[] { new Vector3(1f, 3f, 4.2f) },
                Paths = HubPaths(new Vector2(0.5f, -1f)),
                Roughness = 0.45f, Clusters = 5, PlateauTrees = 45, DecorChance = 0.12f, ArenaHalf = new Vector2Int(5, 3),
                Themes = new[] { ClusterTheme.Forest, ClusterTheme.Rocks },
                Extras = new[]
                {
                    P(PropKind.Frame, 1f, 2f), P(PropKind.PillarTorch, -3.2f, 3.4f), P(PropKind.PillarTorch, 5.2f, 3.4f),
                    P(PropKind.Bench, -6.4f, 1.6f), P(PropKind.Bench, 8.4f, 1.6f, true), P(PropKind.RockM, -5.4f, 5.4f), P(PropKind.Bush, 7.4f, 5.6f)
                },
                Lights = new[] { L(1f, 3.4f, RuneLight, 4.5f, 0.8f, false), L(-3.2f, 4.6f, WarmLight, 3.4f, 0.7f), L(5.2f, 4.6f, WarmLight, 3.4f, 0.7f) }
            };
        }

        // ------------------------------------------------------------------ Shop: merchant camp

        /// <summary>Tüccar kampı: red carpet with a counter, barrels and crates, sign post and a small cooking fire.</summary>
        private static RoomSpec BuildShop()
        {
            return new RoomSpec
            {
                Name = "Room_Forest_Shop_01", Type = RoomType.Shop, MinX = -11, MaxX = 11, MinY = -7, MaxY = 7,
                Shape = (x, y) => RoundBox(x, y, -11, 11, -7, 7, 3),
                Holes = new[] { new RectInt(8, 4, 4, 4) },
                Doors = ThreeDoors(), PlayerSpawn = new Vector2Int(0, -5), Reward = new Vector2Int(0, 0),
                Carpets = new[] { new RectInt(-3, 1, 7, 4) },
                Paths = HubPaths(new Vector2(0.5f, -1f)),
                Roughness = 0.45f, Clusters = 5, PlateauTrees = 45, DecorChance = 0.09f, ArenaHalf = new Vector2Int(5, 3),
                Themes = new[] { ClusterTheme.Camp, ClusterTheme.Forest },
                Extras = new[]
                {
                    P(PropKind.Table, 0.5f, 4.2f), P(PropKind.Barrel, -4.6f, 3.6f), P(PropKind.Barrel, -5.6f, 3.1f), P(PropKind.Jar, -5f, 4.6f),
                    P(PropKind.Crate, 4.7f, 3.7f), P(PropKind.CrateS, 5.7f, 3.3f), P(PropKind.Crate, 5.2f, 4.7f), P(PropKind.Sign, -5.8f, 0.9f),
                    P(PropKind.CampFire, 8f, -3f), P(PropKind.Log, 6.3f, -2.9f), P(PropKind.LogMoss, 9.6f, -2.3f, true)
                },
                Lights = new[] { L(-4.6f, 4.8f, WarmLight, 4f, 0.8f), L(5f, 4.8f, WarmLight, 4f, 0.8f) }
            };
        }

        // ------------------------------------------------------------------ Boss: root arena

        /// <summary>Grumhal'ın arenası: wide oval clearing ringed by giant trees and root stumps, paved empty arena, root pit in the north, exit east.</summary>
        private static RoomSpec BuildBoss()
        {
            var extras = new List<PropPlacement>
            {
                // Root pit (2x2 dark hole) with offerings.
                P(PropKind.Pit, 0f, 5f), P(PropKind.Pit, 1f, 5f), P(PropKind.Pit, 0f, 6f), P(PropKind.Pit, 1f, 6f),
                P(PropKind.StumpB, -2.2f, 5.2f), P(PropKind.StumpB, 3.2f, 5.2f, true), P(PropKind.LogLong, -3.9f, 7f), P(PropKind.LogMoss, 4.7f, 7f, true),
                P(PropKind.Bones, -1.2f, 7.8f), P(PropKind.Skull, 2.2f, 7.9f), P(PropKind.RockM, 0.5f, 8.2f),
                // Torch pillars at the arena rim.
                P(PropKind.PillarTorch, -11f, 3.6f), P(PropKind.PillarTorch, -11f, -3.6f), P(PropKind.PillarTorch, 10.4f, 6f), P(PropKind.PillarTorch, 10.4f, -6f)
            };
            // Root wall: stumps and logs on the inner rim of the oval (skipping the pit and the east exit).
            const int steps = 20;
            for (int i = 0; i < steps; i++)
            {
                float a = i * Mathf.PI * 2f / steps + 0.15f;
                float x = 0.5f + Mathf.Cos(a) * 12.6f, y = 0.5f + Mathf.Sin(a) * 8.7f;
                if (Mathf.Abs(y - 0.5f) < 3.2f && x > 8f) continue;
                if (y > 5f && Mathf.Abs(x - 0.5f) < 6f) continue;
                extras.Add(P(i % 3 == 0 ? PropKind.LogLong : PropKind.StumpB, x, y, i % 2 == 0));
            }
            return new RoomSpec
            {
                Name = "Room_Forest_Boss", Type = RoomType.Boss, MinX = -14, MaxX = 14, MinY = -10, MaxY = 10,
                Shape = (x, y) => Oval(x, y, 14.4f, 10.4f),
                Doors = new[] { new DoorSpec(DoorSide.East, -1) },
                PlayerSpawn = new Vector2Int(0, -8), Reward = new Vector2Int(0, 0),
                Paths = new[] { new PathSpec(0, new Vector2(6f, 0.5f)) },
                StoneDisks = new[] { new Vector3(0.5f, 0.5f, 7f) },
                Roughness = 0.35f, Clusters = 3, PlateauTrees = 95, DecorChance = 0.05f, EliteRoom = true, MaxAlive = 6, SpawnCount = 8,
                ArenaHalf = new Vector2Int(8, 6),
                Themes = new[] { ClusterTheme.Forest, ClusterTheme.Wood },
                GroundTint = new Color(0.82f, 0.88f, 0.8f), WallTint = new Color(0.78f, 0.86f, 0.78f), PropTint = new Color(0.9f, 0.94f, 0.9f),
                Extras = extras.ToArray(),
                Lights = new[]
                {
                    L(0.5f, 6f, RootLight, 4.8f, 0.95f), L(-11f, 4.6f, WarmLight, 4.6f, 0.75f), L(-11f, -2.6f, WarmLight, 4.6f, 0.75f),
                    L(10.4f, 7f, WarmLight, 4.6f, 0.75f), L(10.4f, -5f, WarmLight, 4.6f, 0.75f)
                },
                Waves = new[]
                {
                    new[] { G(Golem, 1, true), G(Wolf, 2) },
                    new[] { G(Witch, 1, true), G(Thrower, 2) },
                    new[] { G(BoarId, 1, true), G(FlameSkull, 2), G(RatId, 1) }
                }
            };
        }
    }
}
