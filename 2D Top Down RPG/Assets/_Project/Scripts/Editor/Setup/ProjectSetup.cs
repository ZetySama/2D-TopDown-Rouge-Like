using System;
using System.Collections.Generic;
using System.Text;
using EmberWick.Roguelite.Core;
using UnityEditor;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Idempotent project configuration: layers, sorting layers, physics, renderer, quality.</summary>
    public static class ProjectSetup
    {
        private const string RendererPath = "Assets/_Project/Settings/Renderer2D.asset";
        private const int FirstLayer = 6;
        private const int LastLayer = 15;

        private static readonly int[][] EnabledPairs =
        {
            new[] { GameLayers.Player, GameLayers.Walls },
            new[] { GameLayers.Enemy, GameLayers.Walls },
            new[] { GameLayers.Player, GameLayers.Enemy },
            new[] { GameLayers.Enemy, GameLayers.Enemy },
            new[] { GameLayers.PlayerHitbox, GameLayers.EnemyHurtbox },
            new[] { GameLayers.EnemyHitbox, GameLayers.PlayerHurtbox },
            new[] { GameLayers.Projectile, GameLayers.Walls },
            new[] { GameLayers.Projectile, GameLayers.PlayerHurtbox },
            new[] { GameLayers.Projectile, GameLayers.EnemyHurtbox },
            new[] { GameLayers.Player, GameLayers.Pickup },
            new[] { GameLayers.Player, GameLayers.Interactable },
        };

        [MenuItem("Tools/Setup/Apply Project Settings")]
        public static void Apply()
        {
            var log = new StringBuilder("[Setup] Apply Project Settings:\n");
            try
            {
                ApplyTagManager(log);
                ApplyPhysics(log);
                ApplyRenderer(log);
                ApplyQuality(log);
                AssetDatabase.SaveAssets();
                Debug.Log(log.ToString());
            }
            catch (Exception e)
            {
                Debug.LogError("[Setup] Apply Project Settings failed: " + e);
            }
        }

        [MenuItem("Tools/Setup/Reimport Third Party Art")]
        public static void ReimportThirdParty()
        {
            int n = PixelArtImportPostprocessor.ForceReimport(new[] { "Assets/ThirdParty/MysticWoods" });
            Debug.Log($"[Setup] Reimported {n} third party texture(s) (PPU 16, Point, Uncompressed, no mipmaps).");
        }

        private static void ApplyTagManager(StringBuilder log)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) { Debug.LogError("[Setup] TagManager.asset not loadable."); return; }
            var so = new SerializedObject(assets[0]);

            SerializedProperty layers = so.FindProperty("layers");
            for (int i = FirstLayer; i <= LastLayer && i < GameLayers.Names.Length; i++)
            {
                string name = GameLayers.Names[i];
                if (name == null) continue;
                SerializedProperty p = layers.GetArrayElementAtIndex(i);
                if (p.stringValue != name)
                {
                    log.AppendLine($"  layer {i}: '{p.stringValue}' -> '{name}'");
                    p.stringValue = name;
                }
            }

            SerializedProperty sorting = so.FindProperty("m_SortingLayers");
            var existing = new List<(string name, int id, bool locked)>();
            for (int i = 0; i < sorting.arraySize; i++)
            {
                SerializedProperty e = sorting.GetArrayElementAtIndex(i);
                existing.Add((e.FindPropertyRelative("name").stringValue,
                              e.FindPropertyRelative("uniqueID").intValue,
                              e.FindPropertyRelative("locked").boolValue));
            }

            var wanted = new List<(string name, int id, bool locked)>();
            var used = new HashSet<int>();
            foreach (var e in existing) used.Add(e.id);
            var rng = new System.Random(12345);

            (string name, int id, bool locked) Find(string n)
            {
                foreach (var e in existing) if (e.name == n) return e;
                int id;
                do { id = rng.Next(1, int.MaxValue); } while (!used.Add(id));
                log.AppendLine("  sorting layer added: " + n);
                return (n, id, false);
            }

            wanted.Add(Find("Default"));
            foreach (string n in SortingLayers.Ordered) wanted.Add(Find(n));
            foreach (var e in existing)
            {
                bool found = false;
                foreach (var w in wanted) if (w.name == e.name) { found = true; break; }
                if (!found) wanted.Add(e);
            }

            bool same = wanted.Count == existing.Count;
            for (int i = 0; same && i < wanted.Count; i++) same = wanted[i].name == existing[i].name;
            if (!same)
            {
                sorting.arraySize = wanted.Count;
                for (int i = 0; i < wanted.Count; i++)
                {
                    SerializedProperty e = sorting.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("name").stringValue = wanted[i].name;
                    e.FindPropertyRelative("uniqueID").intValue = wanted[i].id;
                    e.FindPropertyRelative("locked").boolValue = wanted[i].locked;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine("  TagManager: layers + sorting layers OK");
        }

        private static void ApplyPhysics(StringBuilder log)
        {
            Physics2D.gravity = Vector2.zero;
            for (int a = FirstLayer; a <= LastLayer; a++)
                for (int b = a; b <= LastLayer; b++)
                    Physics2D.IgnoreLayerCollision(a, b, true);
            foreach (int[] pair in EnabledPairs) Physics2D.IgnoreLayerCollision(pair[0], pair[1], false);
            for (int l = FirstLayer; l <= LastLayer; l++) Physics2D.IgnoreLayerCollision(GameLayers.Default, l, false);
            log.AppendLine("  Physics2D: gravity (0,0), collision matrix applied");
        }

        private static void ApplyRenderer(StringBuilder log)
        {
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableObject>(RendererPath);
            if (renderer == null) Debug.LogError("[Setup] Renderer2D asset not found: " + RendererPath);
            else
            {
                var so = new SerializedObject(renderer);
                SerializedProperty mode = so.FindProperty("m_TransparencySortMode");
                SerializedProperty axis = so.FindProperty("m_TransparencySortAxis");
                if (mode == null || axis == null) Debug.LogError("[Setup] Renderer2D sort fields not found.");
                else
                {
                    mode.intValue = (int)TransparencySortMode.CustomAxis;
                    axis.vector3Value = new Vector3(0f, 1f, 0f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(renderer);
                }
            }
            UnityEngine.Rendering.GraphicsSettings.transparencySortMode = TransparencySortMode.CustomAxis;
            UnityEngine.Rendering.GraphicsSettings.transparencySortAxis = new Vector3(0f, 1f, 0f);
            log.AppendLine("  Renderer2D + GraphicsSettings: CustomAxis (0,1,0)");
        }

        private static void ApplyQuality(StringBuilder log)
        {
            string[] names = QualitySettings.names;
            int top = names.Length - 1;
            QualitySettings.SetQualityLevel(top, true);
            QualitySettings.vSyncCount = 1;
            PlayerSettings.runInBackground = true;

            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
            if (assets != null && assets.Length > 0)
            {
                var so = new SerializedObject(assets[0]);
                SerializedProperty cur = so.FindProperty("m_CurrentQuality");
                if (cur != null) { cur.intValue = top; so.ApplyModifiedPropertiesWithoutUndo(); }
            }
            log.AppendLine($"  Quality level: {names[top]}, vSync 1, runInBackground true");
        }
    }
}
