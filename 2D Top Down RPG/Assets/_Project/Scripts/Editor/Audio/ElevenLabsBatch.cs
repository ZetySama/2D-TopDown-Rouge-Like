using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Static entry points for headless use (Unity MCP execute_code).
    /// DryRunMissing() is free; GenerateMissing() spends credits and runs asynchronously without blocking the editor.
    /// </summary>
    public static class ElevenLabsBatch
    {
        private static CancellationTokenSource _cts;

        public static bool IsRunning { get; private set; }
        public static string LastSummary { get; private set; }

        /// <summary>Summarizes what GenerateMissing would do (no API calls). Also written to the console.</summary>
        public static string DryRunMissing(string categoryFilter = null, int maxItems = 0)
        {
            var m = AudioManifest.Load();
            var jobs = ElevenLabsGenerator.Plan(m, categoryFilter, null, true, maxItems);
            return Summarize(jobs, categoryFilter);
        }

        public static string Summarize(List<GenerationJob> jobs, string categoryFilter)
        {
            var sb = new StringBuilder("[Audio dry-run] ").Append(string.IsNullOrEmpty(categoryFilter) ? "all" : categoryFilter).Append(": ");
            sb.Append(ElevenLabsGenerator.Estimate(jobs)).AppendLine();
            var perCat = new SortedDictionary<string, int>();
            int missingVoice = 0;
            foreach (var j in jobs)
            {
                perCat.TryGetValue(j.Entry.category, out int n); perCat[j.Entry.category] = n + 1;
                if (j.Entry.category == AudioManifestRules.Voice && string.IsNullOrEmpty(ElevenLabsGenerator.ResolveVoice(j.Entry))) missingVoice++;
            }
            foreach (var kv in perCat) sb.Append("  ").Append(kv.Key).Append(": ").Append(kv.Value).AppendLine();
            if (missingVoice > 0) sb.Append("  WARNING: ").Append(missingVoice).Append(" voice job(s) have no voiceId (set ELEVENLABS_VOICE_ID).").AppendLine();
            if (!ElevenLabsKey.HasApiKey) sb.AppendLine("  WARNING: API key not found.");
            string s = sb.ToString();
            Debug.Log(s);
            return s;
        }

        /// <summary>Logs remaining characters/credits for the account (async, key never printed).</summary>
        public static async void LogSubscription()
        {
            try
            {
                var sub = await ElevenLabsClient.GetSubscription();
                Debug.Log("[Audio] ElevenLabs tier=" + sub.tier + " status=" + sub.status + " used=" + sub.character_count + "/" + sub.character_limit + " left=" + sub.CharactersLeft);
            }
            catch (Exception ex) { Debug.LogError("[Audio] Subscription query failed: " + ex.Message); }
        }

        /// <summary>Starts generation of missing/stale items (max maxItems jobs, 0 = unlimited). Returns immediately.</summary>
        public static string GenerateMissing(string categoryFilter, int maxItems)
        {
            if (IsRunning) return "Already running.";
            var m = AudioManifest.Load();
            var jobs = ElevenLabsGenerator.Plan(m, categoryFilter, null, true, maxItems);
            return Start(m, jobs);
        }

        public static string GenerateSelected(ICollection<string> ids, bool force)
        {
            if (IsRunning) return "Already running.";
            var m = AudioManifest.Load();
            var jobs = ElevenLabsGenerator.Plan(m, null, ids, !force);
            return Start(m, jobs);
        }

        public static void Cancel() => _cts?.Cancel();

        private static string Start(AudioManifest m, List<GenerationJob> jobs)
        {
            if (jobs.Count == 0) return "Nothing to generate.";
            IsRunning = true;
            _cts = new CancellationTokenSource();
            int pid = Progress.Start("ElevenLabs audio", null, Progress.Options.Managed);
            RunAsync(m, jobs, pid, _cts.Token);
            return "Started " + jobs.Count + " jobs. Watch console for the summary.";
        }

        private static async void RunAsync(AudioManifest m, List<GenerationJob> jobs, int pid, CancellationToken ct)
        {
            try
            {
                LastSummary = await ElevenLabsGenerator.GenerateAsync(m, jobs,
                    (i, n, label) => Progress.Report(pid, n == 0 ? 0f : (float)i / n, label), ct);
                Debug.Log("[Audio] " + LastSummary);
            }
            catch (OperationCanceledException) { LastSummary = "Cancelled."; Debug.LogWarning("[Audio] Generation cancelled."); }
            catch (Exception ex) { LastSummary = "Failed: " + ex.Message; Debug.LogError("[Audio] " + LastSummary); }
            finally { IsRunning = false; Progress.Remove(pid); _cts = null; }
        }
    }
}
