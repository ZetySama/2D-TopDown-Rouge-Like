using System.Collections.Generic;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools.VisualQa
{
    /// <summary>Turns <see cref="QaRoomData"/> + <see cref="ArtRules"/> into a <see cref="QaRoomReport"/>. Pure logic.</summary>
    public static class QaScorer
    {
        public const int MaxScore = 100;
        public const int FailPenalty = 15;
        public const int WarningPenalty = 5;
        /// <summary>Scatter statistics are meaningless below this many decor points.</summary>
        public const int MinScatterPoints = 8;

        /// <summary>Runs every check and computes the score.</summary>
        public static QaRoomReport Score(QaRoomData room, ArtRules rules)
        {
            var report = new QaRoomReport { RoomName = room?.RoomName };
            if (room == null || rules == null)
            {
                Add(report, "qa.input", QaSeverity.Fail, "Room data or rules missing.", 0, 0);
                report.Score = 0;
                return report;
            }

            CheckCombatCoreAndDensity(room, rules.composition, report);
            CheckIdenticalRuns(room, rules.composition, report);
            CheckScatter(room, rules.composition, report);
            CheckFocal(room, rules.composition, report);
            CheckExits(room, rules.composition, report);
            CheckLighting(room, rules.lighting, report);
            CheckCatalog(room, report);
            CheckSorting(room, rules.sorting, report);

            int fails = 0, warnings = 0;
            foreach (var f in report.Findings)
            {
                if (f.Severity == QaSeverity.Fail) fails++;
                else if (f.Severity == QaSeverity.Warning) warnings++;
            }
            report.Score = Mathf.Clamp(MaxScore - FailPenalty * fails - WarningPenalty * warnings, 0, MaxScore);
            return report;
        }

        private static void Add(QaRoomReport r, string rule, QaSeverity sev, string msg, float measured, float expected)
            => r.Findings.Add(new QaFinding(rule, sev, msg, measured, expected));

        private static void Skipped(QaRoomReport r, string rule, string what)
            => Add(r, rule, QaSeverity.Info, what + " skipped (data missing).", 0, 0);

        private static void CheckCombatCoreAndDensity(QaRoomData room, CompositionRules c, QaRoomReport r)
        {
            if (room.Free == null) { Skipped(r, "composition.combat_core", "Combat core check"); return; }
            RectInt core = QaMetrics.LargestFreeRect(room.Free);
            int minW = c.combatCoreMinWidth, minH = c.combatCoreMinHeight;
            bool ok = (core.width >= minW && core.height >= minH) || (core.width >= minH && core.height >= minW);
            if (!ok)
                Add(r, "composition.combat_core", QaSeverity.Fail,
                    $"Largest free rect {core.width}x{core.height} is smaller than {minW}x{minH}.",
                    core.width * core.height, minW * minH);

            if (room.DecorPoints == null) { Skipped(r, "composition.density_gradient", "Density check"); return; }
            if (room.DecorPoints.Count == 0 || core.width <= 0 || core.height <= 0) return;
            // Core is in array coords; shift into the tile-space of the room bounds.
            var shifted = new RectInt(core.x + room.Bounds.x, core.y + room.Bounds.y, core.width, core.height);
            float density = QaMetrics.EdgeToCoreDensity(room.DecorPoints, shifted, room.Bounds);
            if (density < c.minEdgeToCoreDensity)
                Add(r, "composition.density_gradient", QaSeverity.Warning,
                    $"Edge/core decoration density {density:0.00} is below {c.minEdgeToCoreDensity:0.00}.",
                    density, c.minEdgeToCoreDensity);
        }

        private static void CheckIdenticalRuns(QaRoomData room, CompositionRules c, QaRoomReport r)
        {
            if (room.Layers == null) { Skipped(r, "composition.identical_run", "Identical run check"); return; }
            foreach (var layer in room.Layers)
            {
                if (layer == null || layer.IsFill || layer.Cells == null) continue;
                int run = QaMetrics.LongestIdenticalRun(layer.Cells, out int id);
                if (run > c.maxIdenticalRun)
                    Add(r, "composition.identical_run", QaSeverity.Warning,
                        $"Layer '{layer.Name}' has an identical run of {run} (tile {id}), max {c.maxIdenticalRun}.",
                        run, c.maxIdenticalRun);
            }
        }

        private static void CheckScatter(QaRoomData room, CompositionRules c, QaRoomReport r)
        {
            if (room.DecorPoints == null) { Skipped(r, "composition.scatter", "Scatter check"); return; }
            if (room.DecorPoints.Count < MinScatterPoints) return;
            float cv = QaMetrics.NearestNeighbourCv(room.DecorPoints);
            if (cv < c.minScatterCv)
                Add(r, "composition.scatter_grid", QaSeverity.Warning,
                    $"Decor placement looks grid-like (CV {cv:0.00} < {c.minScatterCv:0.00}).", cv, c.minScatterCv);
            if (cv > c.maxScatterCv)
                Add(r, "composition.scatter_noise", QaSeverity.Warning,
                    $"Decor placement looks like noise (CV {cv:0.00} > {c.maxScatterCv:0.00}).", cv, c.maxScatterCv);
        }

        private static void CheckFocal(QaRoomData room, CompositionRules c, QaRoomReport r)
        {
            if (!c.focalRequired) return;
            if (room.ObjectNames == null) { Skipped(r, "composition.focal", "Focal check"); return; }
            var prefixes = c.focalNamePrefixes ?? new string[0];
            foreach (var name in room.ObjectNames)
            {
                if (name == null) continue;
                foreach (var p in prefixes)
                    if (!string.IsNullOrEmpty(p) && name.StartsWith(p, System.StringComparison.Ordinal)) return;
            }
            Add(r, "composition.focal", QaSeverity.Fail, "No focal point object found.", 0, 1);
        }

        private static void CheckExits(QaRoomData room, CompositionRules c, QaRoomReport r)
        {
            if (!c.exitsMustBeReachable) return;
            if (room.Walkable == null || room.Exits == null) { Skipped(r, "layout.exits_reachable", "Exit reachability check"); return; }
            bool[] reached = QaMetrics.Reachable(room.Walkable, room.Spawn, room.Exits);
            for (int i = 0; i < reached.Length; i++)
            {
                if (reached[i]) continue;
                var e = room.Exits[i];
                Add(r, "layout.exits_reachable", QaSeverity.Fail, $"Exit at ({e.x},{e.y}) is not reachable from spawn.", 0, 1);
            }
        }

        private static void CheckLighting(QaRoomData room, LightingRules l, QaRoomReport r)
        {
            if (room.Lights == null) { Skipped(r, "lighting", "Lighting check"); return; }
            bool anyGlobal = false;
            int points = 0, warm = 0;
            foreach (var light in room.Lights)
            {
                if (light == null) continue;
                if (light.IsGlobal)
                {
                    anyGlobal = true;
                    if (light.Intensity < l.globalIntensityMin || light.Intensity > l.globalIntensityMax)
                        Add(r, "lighting.global", QaSeverity.Warning,
                            $"Global light intensity {light.Intensity:0.00} outside [{l.globalIntensityMin:0.00}, {l.globalIntensityMax:0.00}].",
                            light.Intensity, l.globalIntensityMin);
                }
                else
                {
                    points++;
                    if (QaMetrics.IsWarm(light.Color, l.warmHueMin, l.warmHueMax)) warm++;
                }
            }
            if (!anyGlobal)
                Add(r, "lighting.global", QaSeverity.Info, "No global light in room data.", 0, 0);
            if (points < l.pointLightsMin || points > l.pointLightsMax)
                Add(r, "lighting.point_count", QaSeverity.Warning,
                    $"Point light count {points} outside [{l.pointLightsMin}, {l.pointLightsMax}].", points, l.pointLightsMin);
            if (warm < l.warmLightsMin)
                Add(r, "lighting.warm", QaSeverity.Warning,
                    $"Only {warm} warm point lights, need {l.warmLightsMin}.", warm, l.warmLightsMin);
        }

        private static void CheckCatalog(QaRoomData room, QaRoomReport r)
        {
            if (room.UncatalogedSprites == null) { Skipped(r, "catalog.uncataloged", "Catalog check"); return; }
            int n = room.UncatalogedSprites.Count;
            if (n > 0)
                Add(r, "catalog.uncataloged", QaSeverity.Warning, $"{n} sprite(s) are not in the verified catalog.", n, 0);
        }

        private static void CheckSorting(QaRoomData room, SortingRules s, QaRoomReport r)
        {
            if (room.Layers == null) { Skipped(r, "sorting.layer", "Sorting layer check"); }
            else
            {
                var allowed = ParseTilemapLayers(s.tilemapLayers);
                foreach (var layer in room.Layers)
                {
                    if (layer == null || layer.Name == null || !allowed.TryGetValue(layer.Name, out var list)) continue;
                    if (!list.Contains(layer.SortingLayer))
                        Add(r, "sorting.layer", QaSeverity.Fail,
                            $"Tilemap '{layer.Name}' uses sorting layer '{layer.SortingLayer}', allowed: {string.Join("|", list)}.", 0, 1);
                }
            }
            if (room.PropLayerViolations == null) { Skipped(r, "sorting.prop_layer", "Prop layer check"); return; }
            int n = room.PropLayerViolations.Count;
            if (n > 0)
                Add(r, "sorting.prop_layer", QaSeverity.Warning,
                    $"{n} prop renderer(s) are not on sorting layer '{s.propLayer}'.", n, 0);
        }

        private static Dictionary<string, List<string>> ParseTilemapLayers(string[] entries)
        {
            var map = new Dictionary<string, List<string>>();
            if (entries == null) return map;
            foreach (var entry in entries)
            {
                if (string.IsNullOrEmpty(entry)) continue;
                int idx = entry.IndexOf(':');
                if (idx <= 0) continue;
                map[entry.Substring(0, idx)] = new List<string>(entry.Substring(idx + 1).Split('|'));
            }
            return map;
        }
    }
}
