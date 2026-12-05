using System;
using System.Collections.Generic;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools.VisualQa
{
    // ---------------------------------------------------------------------------------------------------------------
    // Contracts of the visual QA pipeline (chief-owned). Data flows:
    //   art-rules.json --JsonUtility--> ArtRules
    //   room prefab --VisualQaRunner (Unity side)--> QaRoomData (plain data, no Unity objects)
    //   QaRoomData + ArtRules --QaScorer.Score--> QaRoomReport (findings + score)
    // QaMetrics (pure functions) and QaScorer are plain C# so they are unit-tested without scenes.
    // ---------------------------------------------------------------------------------------------------------------

    /// <summary>Data of <c>Assets/_Project/Data/Environment/Catalog/art-rules.json</c>. Loaded with JsonUtility.</summary>
    [Serializable]
    public sealed class ArtRules
    {
        public int version = 1;
        public PixelRules pixel = new PixelRules();
        public PaletteRules palette = new PaletteRules();
        public CompositionRules composition = new CompositionRules();
        public LightingRules lighting = new LightingRules();
        public SortingRules sorting = new SortingRules();
    }

    [Serializable]
    public sealed class PixelRules
    {
        public int ppu = 16;
        public string filter = "Point";
        public string compression = "None";
        public int tileSize = 16;
    }

    [Serializable]
    public sealed class PaletteRules
    {
        /// <summary>Hex colours measured from the reference sheets (MysticWoods) that anchor the biome palette.</summary>
        public string[] anchors = new string[0];
        public string outline = "#000000";
        /// <summary>HSV saturation above which a sprite's mean colour is flagged as off-style (0–1).</summary>
        public float maxMeanSaturation = 0.6f;
    }

    [Serializable]
    public sealed class CompositionRules
    {
        /// <summary>Minimum free combat core (tiles, width x height) with no colliding prop or wall.</summary>
        public int combatCoreMinWidth = 10;
        public int combatCoreMinHeight = 7;
        /// <summary>Longest allowed straight run of the identical non-fill tile on an edge/transition tilemap.</summary>
        public int maxIdenticalRun = 6;
        /// <summary>Decoration density outside the combat core divided by inside. Detail belongs at the edges.</summary>
        public float minEdgeToCoreDensity = 1.5f;
        /// <summary>Coefficient of variation of nearest-neighbour distances of props/decals. Below = grid-like placement.</summary>
        public float minScatterCv = 0.3f;
        /// <summary>Above = noise-like, evenly sprinkled placement with no clusters ("salt and pepper").</summary>
        public float maxScatterCv = 1.2f;
        /// <summary>Every room needs a focal point (object named with a focal prefix, see <see cref="focalNamePrefixes"/>).</summary>
        public bool focalRequired = true;
        public string[] focalNamePrefixes = { "Focal_", "CampFire", "Pedestal", "Altar", "Fountain", "Statue" };
        /// <summary>Every door socket must be reachable over walkable cells from the player spawn.</summary>
        public bool exitsMustBeReachable = true;
    }

    [Serializable]
    public sealed class LightingRules
    {
        public float globalIntensityMin = 0.7f;
        public float globalIntensityMax = 0.85f;
        public int pointLightsMin = 2;
        public int pointLightsMax = 8;
        /// <summary>At least this many point lights must be warm (hue in [warmHueMin, warmHueMax], HSV 0–1).</summary>
        public int warmLightsMin = 2;
        public float warmHueMin = 0.02f;
        public float warmHueMax = 0.16f;
    }

    [Serializable]
    public sealed class SortingRules
    {
        /// <summary>Allowed sorting layers per tilemap name ("Ground:Ground", "Walls:Entities|Walls").</summary>
        public string[] tilemapLayers = new string[0];
        public string propLayer = "Entities";
    }

    public enum QaSeverity { Info, Warning, Fail }

    /// <summary>One QA finding. <see cref="Rule"/> is a stable id (e.g. "composition.combat_core").</summary>
    public readonly struct QaFinding
    {
        public readonly string Rule;
        public readonly QaSeverity Severity;
        public readonly string Message;
        public readonly float Measured;
        public readonly float Expected;

        public QaFinding(string rule, QaSeverity severity, string message, float measured, float expected)
        {
            Rule = rule; Severity = severity; Message = message; Measured = measured; Expected = expected;
        }
    }

    /// <summary>A tilemap of a room flattened to sprite ids. -1 = empty cell. Origin = bounds min.</summary>
    public sealed class QaTileLayer
    {
        public string Name;
        public string SortingLayer;
        /// <summary>[x, y] sprite ids; ids index into <see cref="QaRoomData.SpriteKeys"/>.</summary>
        public int[,] Cells;
        /// <summary>True for the opaque fill layer (Ground): identical runs are expected there and not scored.</summary>
        public bool IsFill;
    }

    public sealed class QaLight
    {
        public Vector2 Position;
        public Color Color;
        public float Intensity;
        public bool IsGlobal;
    }

    /// <summary>Everything the scorer needs about one room, extracted by the runner. Grid units = tiles.</summary>
    public sealed class QaRoomData
    {
        public string RoomName;
        /// <summary>Tile-space bounds of the room (camera bounds).</summary>
        public RectInt Bounds;
        /// <summary>[x, y] over <see cref="Bounds"/>: walkable floor and not blocked by a colliding prop.</summary>
        public bool[,] Free;
        /// <summary>[x, y] over <see cref="Bounds"/>: walkable for reachability (props block, triggers do not).</summary>
        public bool[,] Walkable;
        /// <summary>Array coordinates (relative to <see cref="Bounds"/> min), like <see cref="Free"/>.</summary>
        public Vector2Int Spawn;
        /// <summary>Array coordinates (relative to <see cref="Bounds"/> min); may lie just outside the array on the wall edge.</summary>
        public List<Vector2Int> Exits = new List<Vector2Int>();
        public List<QaTileLayer> Layers = new List<QaTileLayer>();
        /// <summary>"texturePath#x,y,w,h" per sprite id; used for catalog lookup.</summary>
        public List<string> SpriteKeys = new List<string>();
        /// <summary>ABSOLUTE tile-space (world) positions of decoration (props + decals), for density and scatter.</summary>
        public List<Vector2> DecorPoints = new List<Vector2>();
        public List<string> ObjectNames = new List<string>();
        public List<QaLight> Lights = new List<QaLight>();
        /// <summary>Sprite keys that are not in the verified catalog.</summary>
        public List<string> UncatalogedSprites = new List<string>();
        /// <summary>Prop renderers whose sorting layer is not <see cref="SortingRules.propLayer"/>.</summary>
        public List<string> PropLayerViolations = new List<string>();
    }

    public sealed class QaRoomReport
    {
        public string RoomName;
        public readonly List<QaFinding> Findings = new List<QaFinding>();
        /// <summary>0–100. 100 minus weighted penalties (Fail 15, Warning 5, Info 0), clamped.</summary>
        public int Score;
        public bool Passed => !Findings.Exists(f => f.Severity == QaSeverity.Fail);
    }
}
