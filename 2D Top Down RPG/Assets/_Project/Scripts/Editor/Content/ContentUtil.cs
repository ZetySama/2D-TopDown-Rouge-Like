using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Shared helpers for the enemy content tools (asset folders, serialized-field writes, error counting).</summary>
    internal static class ContentUtil
    {
        private const string LogTag = "[EnemyContent] ";

        public static int Errors { get; private set; }

        public static void ResetErrors() => Errors = 0;

        public static void Fail(string message)
        {
            Errors++;
            Debug.LogError(LogTag + message);
        }

        public static void EnsureFolder(string assetFolder)
        {
            assetFolder = assetFolder.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            string parent = Path.GetDirectoryName(assetFolder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(assetFolder));
        }

        /// <summary>Writes bytes only when the file is missing or different. Returns true if written.</summary>
        public static bool WriteIfChanged(string assetPath, byte[] bytes)
        {
            EnsureFolder(Path.GetDirectoryName(assetPath));
            string abs = ArtIO.ToAbsolute(assetPath);
            if (File.Exists(abs) && File.ReadAllBytes(abs).SequenceEqual(bytes)) return false;
            File.WriteAllBytes(abs, bytes);
            return true;
        }

        public static byte[] EncodePng(Color32[] pixels, int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            return png;
        }

        public static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Fail("Sprite missing: " + path);
            return sprite;
        }

        public static GameObject SavePrefab(GameObject go, string path)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            if (prefab == null) Fail("Could not save prefab: " + path);
            return prefab;
        }

        public static void SetSorting(Renderer r, string layerName, int order)
        {
            if (r == null) return;
            if (!SortingLayer.layers.Any(l => l.name == layerName)) { Fail("Sorting layer missing: " + layerName); return; }
            r.sortingLayerName = layerName;
            r.sortingOrder = order;
        }

        /// <summary>Writes a serialized (private) field by name. Logs a clear error when the field or value type does not match.</summary>
        public static void Set(UnityEngine.Object target, string field, object value)
        {
            if (target == null) { Fail("Cannot set '" + field + "' on a null target."); return; }
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Fail(target.GetType().Name + " has no serialized field '" + field + "'."); return; }
            if (!Write(p, value, target.GetType().Name + "." + field)) return;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Writes a value into an already resolved property (used for nested wave data).</summary>
        public static bool Write(SerializedProperty p, object value, string label)
        {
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
                    {
                        Fail(label + ": object of type " + o.GetType().Name + " is not assignable.");
                        return false;
                    }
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
                    Fail(label + ": unsupported value type " + value.GetType().Name);
                    return false;
            }
            return true;
        }
    }
}
