using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using EmberWick.Roguelite.Audio;
using EmberWick.Roguelite.Core;
using UnityEditor;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    public enum AudioStatus { Missing, Stale, UpToDate }

    public class GenerationJob
    {
        public AudioManifestEntry Entry;
        public int Variation;   // 1-based
        public string AssetPath;
        public string Hash;
        public AudioStatus Status;
    }

    [Serializable] public class CacheItem { public string path; public string hash; }
    [Serializable] public class CacheFile { public List<CacheItem> items = new List<CacheItem>(); }

    /// <summary>
    /// Editor generation pipeline: plan jobs (cache by prompt+param hash), call ElevenLabs, write mp3, apply import
    /// settings, rebuild AudioCatalog. Post-process (silence trim / loudness normalization) is deferred to Phase 10.
    /// </summary>
    public static class ElevenLabsGenerator
    {
        public const string CachePath = "Assets/_Project/Audio/.cache.json";
        public const string CatalogPath = "Assets/_Project/Data/Audio/AudioCatalog.asset";

        private static CacheFile _cache;

        // ---------- cache ----------

        private static string AbsCache => Path.GetFullPath(Path.Combine(Application.dataPath, "..", CachePath));

        private static CacheFile Cache
        {
            get
            {
                if (_cache != null) return _cache;
                _cache = File.Exists(AbsCache) ? JsonUtility.FromJson<CacheFile>(File.ReadAllText(AbsCache)) : new CacheFile();
                return _cache ?? (_cache = new CacheFile());
            }
        }

        public static void ReloadCache() => _cache = null;

        private static void SaveCache()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AbsCache));
            File.WriteAllText(AbsCache, JsonUtility.ToJson(Cache, true), new UTF8Encoding(false));
        }

        private static string CachedHash(string path)
        {
            var items = Cache.items;
            for (int i = 0; i < items.Count; i++) if (items[i].path == path) return items[i].hash;
            return null;
        }

        private static void SetCached(string path, string hash)
        {
            var items = Cache.items;
            for (int i = 0; i < items.Count; i++) if (items[i].path == path) { items[i].hash = hash; return; }
            items.Add(new CacheItem { path = path, hash = hash });
        }

        // ---------- planning ----------

        public static string ResolveVoice(AudioManifestEntry e)
            => !string.IsNullOrEmpty(e.voiceId) ? e.voiceId : ElevenLabsKey.VoiceForSpeaker(e.speaker);

        public static string ResolveModel(AudioManifest m)
            => !string.IsNullOrEmpty(m.modelId) ? m.modelId : (ElevenLabsKey.ModelId ?? ElevenLabsClient.DefaultTtsModel);

        public static GenerationJob MakeJob(AudioManifest m, AudioManifestEntry e, int variation)
        {
            string path = AudioManifestRules.AssetPath(e, variation);
            string model = e.category == AudioManifestRules.Voice ? ResolveModel(m) : string.Empty;
            string hash = AudioManifestRules.ComputeHash(e, variation, e.category == AudioManifestRules.Voice ? ResolveVoice(e) : "", model, ElevenLabsClient.DefaultOutputFormat);
            AudioStatus status;
            string abs = Path.GetFullPath(Path.Combine(Application.dataPath, "..", path));
            if (!File.Exists(abs)) status = AudioStatus.Missing;
            else status = CachedHash(path) == hash ? AudioStatus.UpToDate : AudioStatus.Stale;
            return new GenerationJob { Entry = e, Variation = variation, AssetPath = path, Hash = hash, Status = status };
        }

        public static AudioStatus EntryStatus(AudioManifest m, AudioManifestEntry e)
        {
            AudioStatus worst = AudioStatus.UpToDate;
            int n = AudioManifestRules.VariationCount(e);
            for (int v = 1; v <= n; v++)
            {
                var s = MakeJob(m, e, v).Status;
                if (s == AudioStatus.Missing) return s;
                if (s == AudioStatus.Stale) worst = s;
            }
            return worst;
        }

        /// <summary>Jobs for entries passing the filters. onlyNeeded skips up-to-date files unless force is set.</summary>
        public static List<GenerationJob> Plan(AudioManifest m, string categoryFilter, ICollection<string> ids, bool onlyNeeded, int maxItems = 0)
        {
            var list = new List<GenerationJob>();
            bool anyCat = string.IsNullOrEmpty(categoryFilter) || categoryFilter == "all";
            foreach (var e in m.entries)
            {
                if (!anyCat && e.category != categoryFilter) continue;
                if (ids != null && !ids.Contains(e.id)) continue;
                int n = AudioManifestRules.VariationCount(e);
                for (int v = 1; v <= n; v++)
                {
                    var job = MakeJob(m, e, v);
                    if (onlyNeeded && job.Status == AudioStatus.UpToDate) continue;
                    list.Add(job);
                    if (maxItems > 0 && list.Count >= maxItems) return list;
                }
            }
            return list;
        }

        public static AudioCostEstimator.Estimate Estimate(List<GenerationJob> jobs)
        {
            var entries = new List<AudioManifestEntry>(jobs.Count);
            foreach (var j in jobs) entries.Add(j.Entry);
            return AudioCostEstimator.Sum(entries);
        }

        // ---------- generation ----------

        public static async Task<string> GenerateAsync(AudioManifest m, List<GenerationJob> jobs, Action<int, int, string> progress, CancellationToken ct)
        {
            int ok = 0, failed = 0, skipped = 0;
            bool musicBlocked = false;
            var errors = new StringBuilder();
            for (int i = 0; i < jobs.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                var job = jobs[i];
                var e = job.Entry;
                progress?.Invoke(i, jobs.Count, e.id + " #" + job.Variation);
                if (e.category == AudioManifestRules.Music && musicBlocked) { skipped++; continue; }
                try
                {
                    byte[] data = await Request(m, e, ct);
                    string abs = Path.GetFullPath(Path.Combine(Application.dataPath, "..", job.AssetPath));
                    Directory.CreateDirectory(Path.GetDirectoryName(abs));
                    File.WriteAllBytes(abs, data);
                    SetCached(job.AssetPath, job.Hash);
                    SaveCache();
                    AssetDatabase.ImportAsset(job.AssetPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                    ApplyImportSettings(job.AssetPath, e.category);
                    ok++;
                }
                catch (OperationCanceledException) { throw; }
                catch (ElevenLabsException ex)
                {
                    failed++;
                    errors.AppendLine(e.id + ": " + ex.Message);
                    if (ex.StatusCode == 401) { errors.AppendLine("Auth failed, aborting."); break; }
                    if (e.category == AudioManifestRules.Music && (ex.StatusCode == 402 || ex.StatusCode == 403 || ex.StatusCode == 404)) musicBlocked = true;
                }
                catch (Exception ex) { failed++; errors.AppendLine(e.id + ": " + ex.Message); }
            }
            progress?.Invoke(jobs.Count, jobs.Count, "done");
            AssetDatabase.SaveAssets();
            int bound = RebuildCatalog(m);
            return "ElevenLabs: " + ok + " generated, " + failed + " failed, " + skipped + " skipped (music blocked). Catalog entries: " + bound
                   + (errors.Length > 0 ? "\n" + errors : "");
        }

        private static Task<byte[]> Request(AudioManifest m, AudioManifestEntry e, CancellationToken ct)
        {
            switch (e.category)
            {
                case AudioManifestRules.Voice:
                    return ElevenLabsClient.TextToSpeech(ResolveVoice(e), e.text, ResolveModel(m), VoiceSettingsDto.Default, ct: ct);
                case AudioManifestRules.Music:
                    return ElevenLabsClient.Music(e.prompt, e.duration, true, ct: ct);
                default:
                    return ElevenLabsClient.SoundEffect(e.prompt, e.duration, e.promptInfluence, e.loop, ct: ct);
            }
        }

        public static void ApplyImportSettings(string assetPath, string category)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (imp == null) return;
            var s = imp.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            switch (category)
            {
                case AudioManifestRules.Music:
                case AudioManifestRules.Ambience: s.loadType = AudioClipLoadType.Streaming; break;
                case AudioManifestRules.Voice: s.loadType = AudioClipLoadType.CompressedInMemory; break;
                default: s.loadType = AudioClipLoadType.DecompressOnLoad; break;
            }
            imp.defaultSampleSettings = s;
            imp.loadInBackground = category == AudioManifestRules.Music;
            imp.SaveAndReimport();
        }

        // ---------- catalog ----------

        /// <summary>Creates/updates the AudioCatalog from files present on disk. Returns number of catalog entries bound.</summary>
        public static int RebuildCatalog(AudioManifest m)
        {
            string dir = Path.GetDirectoryName(CatalogPath);
            Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", dir)));
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<AudioCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            int bound = 0;
            foreach (var e in m.entries)
            {
                var clips = LoadClips(e);
                if (clips.Length == 0) continue;
                switch (e.category)
                {
                    case AudioManifestRules.Sfx:
                    case AudioManifestRules.Ui:
                        if (Enum.TryParse(e.id, out SfxId sid) && sid != SfxId.None)
                        {
                            catalog.UpsertSfx(sid, clips, e.category == AudioManifestRules.Ui ? AudioBus.Ui : AudioBus.Sfx, e.loop); bound++;
                        }
                        break;
                    case AudioManifestRules.Music:
                        if (Enum.TryParse(e.id, out MusicId mid) && mid != MusicId.None)
                        {
                            AudioClip combat = null;
                            if (e.id.EndsWith("Explore", StringComparison.Ordinal))
                            {
                                var partner = m.Find(e.id.Substring(0, e.id.Length - "Explore".Length) + "Combat");
                                if (partner != null) { var pc = LoadClips(partner); if (pc.Length > 0) combat = pc[0]; }
                            }
                            catalog.UpsertMusic(mid, clips[0], combat, e.loop); bound++;
                        }
                        break;
                    case AudioManifestRules.Voice:
                        catalog.UpsertNamed(e.id, clips, AudioBus.Voice, false); bound++; break;
                    case AudioManifestRules.Ambience:
                        catalog.UpsertNamed(e.id, clips, AudioBus.Ambience, true); bound++; break;
                }
            }
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return bound;
        }

        public static AudioClip[] LoadClips(AudioManifestEntry e)
        {
            var list = new List<AudioClip>();
            int n = AudioManifestRules.VariationCount(e);
            for (int v = 1; v <= n; v++)
            {
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioManifestRules.AssetPath(e, v));
                if (c != null) list.Add(c);
            }
            return list.ToArray();
        }
    }
}
