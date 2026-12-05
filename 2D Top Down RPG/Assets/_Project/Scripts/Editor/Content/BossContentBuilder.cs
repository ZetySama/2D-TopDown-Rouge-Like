using System;
using System.Collections.Generic;
using System.IO;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Idempotent builder for the Grumhal boss content (Phase 5): Golem-based art (2x, moss/bark tint) + animator, dialogue assets (GDD 9.1 / 12.2 lines),
    /// BossDefinition, boss prefab and the Boss room wiring. Menu: Tools/Setup/Build Grumhal Boss. Requires Build Enemy Content first.
    /// </summary>
    public static partial class BossContentBuilder
    {
        private const string LogTag = "[BossContent] ";
        private const string Root = "Assets/_Project";
        private const string ArtDir = Root + "/Art/Bosses/Grumhal";
        private const string FramesDir = ArtDir + "/Frames";
        private const string AnimDir = ArtDir + "/Anim";
        private const string DataDir = Root + "/Data/Bosses";
        private const string DialogueDir = DataDir + "/Dialogue";
        private const string PrefabDir = Root + "/Prefabs/Bosses";
        private const string VoiceDir = Root + "/Audio/Voice";
        private const string BossAssetPath = DataDir + "/Boss_Grumhal.asset";
        private const string BossPrefabPath = PrefabDir + "/Boss_Grumhal.prefab";
        private const string ControllerPath = AnimDir + "/Grumhal.controller";
        private const string BossId = "grumhal";

        private static readonly Color SpeakerColor = new Color(1f, 0.62f, 0.25f, 1f);

        private static readonly string[] AnimNames = { "idle", "telegraph", "attack", "hurt", "death" };

        private sealed class LineSpec
        {
            public string AssetName, VoicePrefix, Key, Text;
            public EncounterFilter Encounter;
            public LineSpec(string asset, string voice, string key, string text, EncounterFilter encounter = EncounterFilter.Any)
            {
                AssetName = asset; VoicePrefix = voice; Key = key; Text = text; Encounter = encounter;
            }
        }

        // Exact lines from GDD 9.1 / 12.2 and brief 6.3.
        private static readonly LineSpec[] Lines =
        {
            new LineSpec("Dialogue_Grumhal_Intro", "voice_grumhal_intro", "dialogue.grumhal.intro",
                "Köklerim kemiklerini sökecek, böcek. Ormanım leşinle beslenecek.", EncounterFilter.FirstOnly),
            new LineSpec("Dialogue_Grumhal_Repeat", "voice_grumhal_repeat", "dialogue.grumhal.repeat",
                "Yine mi sen? Ölmeyi bu kadar seven birini ilk kez görüyorum.", EncounterFilter.RepeatOnly),
            new LineSpec("Dialogue_Grumhal_Phase2", "voice_grumhal_phase2", "dialogue.grumhal.phase2",
                "Kabuğumu çatlatan sen misin? Bu kabuk ağaçlardan eski, solucan."),
            new LineSpec("Dialogue_Grumhal_Phase3", "voice_grumhal_phase3", "dialogue.grumhal.phase3",
                "Yeter! Yeter artık! Seni toprakla birlikte yutacağım!"),
            new LineSpec("Dialogue_Grumhal_PlayerDied", "voice_grumhal_playerdied", "dialogue.grumhal.playerdied",
                "Toprağa karış, böcek. Yarın bir başka fidan yeşerir."),
            new LineSpec("Dialogue_Grumhal_Defeat", "voice_grumhal_defeat", "dialogue.grumhal.defeat",
                "Kökler... çekiliyor. Hâlâ... benim orman... mı?")
        };

        private const float LineHold = 2.8f;

        [MenuItem("Tools/Setup/Build Grumhal Boss")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError(LogTag + "Exit Play Mode first.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            ContentUtil.ResetErrors();
            try
            {
                Dictionary<string, Sprite> sprites = BuildArt();
                BuildController(sprites);
                var dialogues = new Dictionary<string, DialogueDefinition>();
                foreach (LineSpec spec in Lines) dialogues[spec.AssetName] = EnsureDialogue(spec, sprites["idle_0"]);
                AssetDatabase.SaveAssets();

                BossDefinition definition = EnsureDefinition(dialogues);
                AssetDatabase.SaveAssets();

                BossBrain prefab = BuildBossPrefab(definition, sprites["idle_0"]);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                WireBossRoom(definition, prefab);
                AssetDatabase.SaveAssets();

                if (ContentUtil.Errors == 0) Debug.Log(LogTag + "Grumhal built: art, controller, 6 dialogues, definition, prefab, boss room wired.");
                else Debug.LogWarning(LogTag + "Finished with " + ContentUtil.Errors + " problem(s). See errors above.");
            }
            catch (Exception e)
            {
                Debug.LogError(LogTag + "Build failed: " + e);
            }
        }

        // ------------------------------------------------------------------ art

        private static string FramePath(string anim, int index) => FramesDir + "/grumhal_" + anim + "_" + index.ToString("00") + ".png";

        private static float Fps(string anim)
        {
            switch (anim)
            {
                case "idle": return 6f;
                case "telegraph": return 6f;
                case "attack": return 12f;
                case "hurt": return 10f;
                case "death": return 8f;
                default: return 10f;
            }
        }

        private static bool Loops(string anim) => anim == "idle";

        private static void BuildController(Dictionary<string, Sprite> sprites)
        {
            ContentUtil.EnsureFolder(AnimDir);
            foreach (string anim in AnimNames)
            {
                var list = new List<Sprite>();
                for (int i = 0; sprites.TryGetValue(anim + "_" + i, out Sprite s); i++) list.Add(s);
                if (list.Count == 0) { ContentUtil.Fail("No sprites for clip " + anim); continue; }

                string clipPath = AnimDir + "/grumhal_" + anim + ".anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                if (clip == null)
                {
                    clip = new AnimationClip { name = Path.GetFileNameWithoutExtension(clipPath) };
                    AssetDatabase.CreateAsset(clip, clipPath);
                }
                float fps = Fps(anim);
                clip.frameRate = fps;
                var binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
                var keys = new ObjectReferenceKeyframe[list.Count];
                for (int i = 0; i < list.Count; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = list[i] };
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = Loops(anim);
                settings.stopTime = list.Count / fps;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                EditorUtility.SetDirty(clip);
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleState = null;
            foreach (string anim in AnimNames)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "/grumhal_" + anim + ".anim");
                if (clip == null) continue;
                AnimatorState state = null;
                foreach (ChildAnimatorState cs in sm.states) if (cs.state.name == anim) { state = cs.state; break; }
                if (state == null) state = sm.AddState(anim);
                state.motion = clip;
                if (anim == "idle") idleState = state;
            }
            if (idleState != null) sm.defaultState = idleState;
            EditorUtility.SetDirty(controller);
        }

        // ------------------------------------------------------------------ dialogue

        private static AudioClip FindVoice(string prefix)
        {
            string[] guids = AssetDatabase.FindAssets(prefix + " t:AudioClip", new[] { VoiceDir });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path).StartsWith(prefix, StringComparison.Ordinal))
                    return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            Debug.LogWarning(LogTag + "No voice clip for '" + prefix + "' in " + VoiceDir + " (dialogue will run on text hold only).");
            return null;
        }

        private static DialogueDefinition EnsureDialogue(LineSpec spec, Sprite portrait)
        {
            ContentUtil.EnsureFolder(DialogueDir);
            string path = DialogueDir + "/" + spec.AssetName + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<DialogueDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<DialogueDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }

            ContentUtil.Set(asset, "_id", spec.AssetName);
            ContentUtil.Set(asset, "_speakerKey", "speaker.grumhal");
            ContentUtil.Set(asset, "_defaultSpeaker", "GRUMHAL");
            ContentUtil.Set(asset, "_speakerColor", SpeakerColor);
            ContentUtil.Set(asset, "_portrait", portrait);

            var so = new SerializedObject(asset);
            SerializedProperty lines = so.FindProperty("_lines");
            lines.arraySize = 1;
            SerializedProperty line = lines.GetArrayElementAtIndex(0);
            line.FindPropertyRelative("TextKey").stringValue = spec.Key;
            line.FindPropertyRelative("DefaultText").stringValue = spec.Text;
            line.FindPropertyRelative("Voice").objectReferenceValue = FindVoice(spec.VoicePrefix);
            line.FindPropertyRelative("Hold").floatValue = LineHold;
            SerializedProperty cond = so.FindProperty("_conditions");
            cond.FindPropertyRelative("Encounter").enumValueIndex = (int)spec.Encounter;
            cond.FindPropertyRelative("MinDeathCount").intValue = 0;
            cond.FindPropertyRelative("WeaponId").stringValue = string.Empty;
            cond.FindPropertyRelative("MinCurseLevel").intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        // ------------------------------------------------------------------ definition

        private struct PhaseSpec
        {
            public string Label;
            public float TelegraphScale, IdleTime, MoveSpeed, PreferredRange;
            public (BossAttackKind kind, float weight)[] Attacks;
            public string Transition;
        }

        private static readonly PhaseSpec[] Phases =
        {
            new PhaseSpec
            {
                Label = "Ormanın Sahibi", TelegraphScale = 1f, IdleTime = 1.2f, MoveSpeed = 2.4f, PreferredRange = 4.5f,
                Attacks = new[] { (BossAttackKind.RootEruption, 3f), (BossAttackKind.BarkSlam, 2f), (BossAttackKind.ThornVolley, 2f) }
            },
            new PhaseSpec
            {
                Label = "Kabuğu Kalın", TelegraphScale = 0.9f, IdleTime = 1.0f, MoveSpeed = 2.8f, PreferredRange = 4.5f,
                Attacks = new[] { (BossAttackKind.RootEruption, 3f), (BossAttackKind.BarkSlam, 2f), (BossAttackKind.ThornVolley, 2f), (BossAttackKind.SummonSaplings, 1.5f) },
                Transition = "Dialogue_Grumhal_Phase2"
            },
            new PhaseSpec
            {
                Label = "Kuduz Kabuk", TelegraphScale = 0.8f, IdleTime = 0.8f, MoveSpeed = 3.5f, PreferredRange = 4f,
                Attacks = new[] { (BossAttackKind.RootEruption, 2f), (BossAttackKind.BarkSlam, 2f), (BossAttackKind.ThornVolley, 2f), (BossAttackKind.SummonSaplings, 1f), (BossAttackKind.Charge, 3f) },
                Transition = "Dialogue_Grumhal_Phase3"
            }
        };

        private static BossDefinition EnsureDefinition(Dictionary<string, DialogueDefinition> dialogues)
        {
            ContentUtil.EnsureFolder(DataDir);
            var def = AssetDatabase.LoadAssetAtPath<BossDefinition>(BossAssetPath);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<BossDefinition>();
                AssetDatabase.CreateAsset(def, BossAssetPath);
            }

            ContentUtil.Set(def, "_id", BossId);
            ContentUtil.Set(def, "_nameKey", "boss.grumhal.name");
            ContentUtil.Set(def, "_defaultName", "GRUMHAL");
            ContentUtil.Set(def, "_titleKey", "boss.grumhal.title");
            ContentUtil.Set(def, "_defaultTitle", "Çürükorman'ın Kabuk Kralı");
            ContentUtil.Set(def, "_music", MusicId.BossGrumhal);
            ContentUtil.Set(def, "_maxHealth", 2800f);

            var so = new SerializedObject(def);
            SerializedProperty thresholds = so.FindProperty("_phaseThresholds");
            thresholds.arraySize = 2;
            thresholds.GetArrayElementAtIndex(0).floatValue = 0.66f;
            thresholds.GetArrayElementAtIndex(1).floatValue = 0.33f;

            SerializedProperty phases = so.FindProperty("_phases");
            phases.arraySize = Phases.Length;
            for (int i = 0; i < Phases.Length; i++)
            {
                PhaseSpec spec = Phases[i];
                SerializedProperty phase = phases.GetArrayElementAtIndex(i);
                phase.FindPropertyRelative("Label").stringValue = spec.Label;
                phase.FindPropertyRelative("TelegraphScale").floatValue = spec.TelegraphScale;
                phase.FindPropertyRelative("IdleTime").floatValue = spec.IdleTime;
                phase.FindPropertyRelative("MoveSpeed").floatValue = spec.MoveSpeed;
                phase.FindPropertyRelative("PreferredRange").floatValue = spec.PreferredRange;
                SerializedProperty attacks = phase.FindPropertyRelative("Attacks");
                attacks.arraySize = spec.Attacks.Length;
                for (int a = 0; a < spec.Attacks.Length; a++)
                {
                    SerializedProperty entry = attacks.GetArrayElementAtIndex(a);
                    entry.FindPropertyRelative("Attack").enumValueIndex = (int)spec.Attacks[a].kind;
                    entry.FindPropertyRelative("Weight").floatValue = spec.Attacks[a].weight;
                }
                SerializedProperty transitions = phase.FindPropertyRelative("TransitionDialogues");
                if (spec.Transition != null && dialogues.TryGetValue(spec.Transition, out DialogueDefinition d))
                {
                    transitions.arraySize = 1;
                    transitions.GetArrayElementAtIndex(0).objectReferenceValue = d;
                }
                else transitions.arraySize = 0;
            }

            WriteDialogueList(so.FindProperty("_introDialogues"), dialogues, "Dialogue_Grumhal_Intro", "Dialogue_Grumhal_Repeat");
            WriteDialogueList(so.FindProperty("_defeatDialogues"), dialogues, "Dialogue_Grumhal_Defeat");
            WriteDialogueList(so.FindProperty("_playerDiedDialogues"), dialogues, "Dialogue_Grumhal_PlayerDied");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(def);
            return def;
        }

        private static void WriteDialogueList(SerializedProperty list, Dictionary<string, DialogueDefinition> dialogues, params string[] names)
        {
            list.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = dialogues.TryGetValue(names[i], out DialogueDefinition d) ? d : null;
        }
    }
}
