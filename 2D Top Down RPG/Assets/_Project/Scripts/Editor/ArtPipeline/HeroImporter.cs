using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Imports hero PixelLab frames from ArtSource and builds animation clips and the Hero animator controller.</summary>
    public static class HeroImporter
    {
        private const string HeroRoot = "Assets/_Project/Art/Characters/Hero";
        private const string FramesDir = HeroRoot + "/Frames";
        private const string RotationsDir = HeroRoot + "/Rotations";
        private const string AnimDir = HeroRoot + "/Anim";
        private const string ControllerPath = AnimDir + "/Hero.controller";

        [MenuItem("Tools/Art/Import Hero From ArtSource")]
        public static void ImportHero()
        {
            string src = Path.Combine(ArtIO.RepoRoot, "ArtSource", "PixelLab", "hero", "Idle");
            if (!Directory.Exists(src))
            {
                Debug.LogError("[Art] Hero source folder not found: " + src);
                return;
            }

            int copied = 0;
            var framePaths = new Dictionary<string, List<string>>(); // clip name -> ordered asset paths

            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (var anim in ArtNaming.HeroAnimations)
                {
                    foreach (string dir in anim.Directions)
                    {
                        string srcDir = Path.Combine(src, "animations", anim.Name, dir);
                        if (!Directory.Exists(srcDir)) { Debug.LogError("[Art] Missing source folder: " + srcDir); continue; }

                        var files = new List<(int idx, string path)>();
                        foreach (string f in Directory.GetFiles(srcDir, "frame_*.png"))
                        {
                            int idx = ArtNaming.ParseFrameIndex(f);
                            if (idx >= 0) files.Add((idx, f));
                        }
                        files.Sort((a, b) => a.idx.CompareTo(b.idx));

                        var list = new List<string>();
                        foreach (var (idx, path) in files)
                        {
                            string assetPath = FramesDir + "/" + ArtNaming.FrameFileName(anim.Name, dir, idx);
                            if (ArtIO.CopyIfChanged(path, ArtIO.ToAbsolute(assetPath))) copied++;
                            list.Add(assetPath);
                        }
                        framePaths[ArtNaming.ClipName(anim.Name, dir)] = list;
                    }
                }

                foreach (string dir in ArtNaming.RotationDirections)
                {
                    string srcFile = Path.Combine(src, "rotations", dir + ".png");
                    string assetPath = RotationsDir + "/" + ArtNaming.RotationFileName(dir);
                    if (ArtIO.CopyIfChanged(srcFile, ArtIO.ToAbsolute(assetPath))) copied++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            int clips = BuildClips(framePaths);
            BuildController();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Art] Hero import done: {copied} file(s) copied, {clips} clip(s) updated, controller {ControllerPath}.");
        }

        private static int BuildClips(Dictionary<string, List<string>> framePaths)
        {
            EnsureFolder(AnimDir);
            int count = 0;
            foreach (var anim in ArtNaming.HeroAnimations)
            {
                foreach (string dir in anim.Directions)
                {
                    string clipName = ArtNaming.ClipName(anim.Name, dir);
                    if (!framePaths.TryGetValue(clipName, out var paths) || paths.Count == 0)
                    {
                        Debug.LogError("[Art] No frames for clip " + clipName);
                        continue;
                    }

                    var sprites = new List<Sprite>();
                    foreach (string p in paths)
                    {
                        var s = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                        if (s == null) Debug.LogError("[Art] Sprite not loadable: " + p);
                        else sprites.Add(s);
                    }
                    if (sprites.Count == 0) continue;

                    string clipPath = AnimDir + "/" + clipName + ".anim";
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                    if (clip == null)
                    {
                        clip = new AnimationClip { name = clipName };
                        AssetDatabase.CreateAsset(clip, clipPath);
                    }

                    clip.frameRate = anim.Fps;
                    var binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
                    var keys = new ObjectReferenceKeyframe[sprites.Count];
                    for (int i = 0; i < sprites.Count; i++)
                        keys[i] = new ObjectReferenceKeyframe { time = i / (float)anim.Fps, value = sprites[i] };
                    AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

                    AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                    settings.loopTime = anim.Loop;
                    settings.stopTime = sprites.Count / (float)anim.Fps;
                    AnimationUtility.SetAnimationClipSettings(clip, settings);
                    EditorUtility.SetDirty(clip);
                    count++;
                }
            }
            return count;
        }

        private static void BuildController()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleS = null;

            foreach (var anim in ArtNaming.HeroAnimations)
            {
                foreach (string dir in anim.Directions)
                {
                    string stateName = ArtNaming.StateName(anim.Name, dir);
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "/" + ArtNaming.ClipName(anim.Name, dir) + ".anim");
                    if (clip == null) { Debug.LogError("[Art] Clip missing for state " + stateName); continue; }

                    AnimatorState state = null;
                    foreach (var cs in sm.states) if (cs.state.name == stateName) { state = cs.state; break; }
                    if (state == null) state = sm.AddState(stateName);
                    state.motion = clip;
                    if (stateName == "idle_s") idleS = state;
                }
            }

            if (idleS != null) sm.defaultState = idleS;
            else Debug.LogError("[Art] State idle_s not created; default state unchanged.");
            EditorUtility.SetDirty(controller);
        }

        private static void EnsureFolder(string assetFolder)
        {
            Directory.CreateDirectory(ArtIO.ToAbsolute(assetFolder));
            AssetDatabase.Refresh();
        }
    }
}
