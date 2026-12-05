using System.IO;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Quality check part of <see cref="ForestRoomsBuilder"/>: renders a room prefab top-down into a PNG for visual review.</summary>
    public static partial class ForestRoomsBuilder
    {
        private const string PreviewDir = "Temp/RoomPreviews";
        private const int PreviewPixelsPerTile = 24;
        private const float PreviewCameraDistance = 10f;
        private static readonly Color PreviewBackground = new Color(0.05f, 0.04f, 0.07f, 1f);

        [MenuItem("Tools/Setup/Render Forest Room Previews")]
        public static void RenderAllPreviews()
        {
            RoomSpec[] specs = BuildSpecs();
            int ok = 0;
            for (int i = 0; i < specs.Length; i++)
                if (RenderPreview(RoomPrefabPath(specs[i].Name), PreviewDir + "/" + specs[i].Name + ".png")) ok++;
            Debug.Log(LogTag + "Previews rendered: " + ok + "/" + specs.Length + " in " + PreviewDir);
        }

        /// <summary>
        /// Instantiates the room prefab in a temporary preview scene, renders it with an orthographic camera (global light + the
        /// room's own lights) and writes a PNG. <paramref name="outPng"/> is relative to the project folder (e.g. Temp/RoomPreviews/x.png).
        /// </summary>
        public static bool RenderPreview(string roomPrefabPath, string outPng)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(roomPrefabPath);
            if (prefab == null) { Debug.LogError(LogTag + "Preview: prefab not found " + roomPrefabPath); return false; }

            Scene scene = EditorSceneManager.NewPreviewScene();
            RenderTexture rt = null;
            Texture2D tex = null;
            Camera cam = null;
            RenderTexture previous = RenderTexture.active;
            try
            {
                var room = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                Vector2 center = Vector2.zero, size = new Vector2(32f, 22f);
                var controller = room.GetComponent<RoomController>();
                if (controller != null && controller.CameraBounds is BoxCollider2D box)
                {
                    center = box.transform.TransformPoint(box.offset);
                    size = box.size;
                }
                ShowPreviewIcons(room);

                var lightGo = new GameObject("PreviewGlobalLight");
                SceneManager.MoveGameObjectToScene(lightGo, scene);
                var global = lightGo.AddComponent<Light2D>();
                global.lightType = Light2D.LightType.Global;
                global.color = BiomeLight;
                global.intensity = BiomeLightIntensity;

                var camGo = new GameObject("PreviewCamera");
                SceneManager.MoveGameObjectToScene(camGo, scene);
                cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = size.y * 0.5f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = PreviewBackground;
                cam.scene = scene;
                cam.transform.position = new Vector3(center.x, center.y, -PreviewCameraDistance);
                int w = Mathf.RoundToInt(size.x * PreviewPixelsPerTile), h = Mathf.RoundToInt(size.y * PreviewPixelsPerTile);
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                cam.aspect = size.x / size.y;

                var request = new RenderPipeline.StandardRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
                else cam.Render();

                RenderTexture.active = rt;
                tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                string dir = Path.GetDirectoryName(outPng);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllBytes(outPng, tex.EncodeToPNG());
                Debug.Log(LogTag + "Preview written: " + outPng + " (" + w + "x" + h + ")");
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError(LogTag + "Preview failed for " + roomPrefabPath + ": " + e);
                return false;
            }
            finally
            {
                RenderTexture.active = previous;
                if (cam != null) cam.targetTexture = null;
                if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
                if (tex != null) Object.DestroyImmediate(tex);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>Edit-mode instances never run DoorView.Awake/Configure, so put sample reward icons on the pedestals for the picture.</summary>
        private static void ShowPreviewIcons(GameObject room)
        {
            RewardType[] sample = { RewardType.Boon, RewardType.Weapon, RewardType.Gold };
            DoorView[] views = room.GetComponentsInChildren<DoorView>(true);
            for (int i = 0; i < views.Length; i++)
            {
                var so = new SerializedObject(views[i]);
                var iconRenderer = so.FindProperty("_iconRenderer")?.objectReferenceValue as SpriteRenderer;
                var icons = so.FindProperty("_icons")?.objectReferenceValue as RewardIconSet;
                if (iconRenderer == null || icons == null) continue;
                if (icons.TryGet(sample[i % sample.Length], out Sprite sprite, out Color tint)) { iconRenderer.sprite = sprite; iconRenderer.color = tint; }
            }
        }
    }
}
