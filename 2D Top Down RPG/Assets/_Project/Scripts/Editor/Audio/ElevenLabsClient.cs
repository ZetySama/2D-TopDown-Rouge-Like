using System;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace EmberWick.Roguelite.EditorTools
{
    [Serializable]
    public class SubscriptionInfo
    {
        public string tier;
        public string status;
        public long character_count;
        public long character_limit;
        public long CharactersLeft => character_limit - character_count;
    }

    /// <summary>TTS voice_settings (all optional on the API side).</summary>
    public struct VoiceSettingsDto
    {
        public float Stability, SimilarityBoost, Style, Speed;
        public static VoiceSettingsDto Default => new VoiceSettingsDto { Stability = 0.35f, SimilarityBoost = 0.75f, Style = 0.4f, Speed = 1f };
    }

    public class ElevenLabsException : Exception
    {
        public long StatusCode { get; }
        public ElevenLabsException(long status, string message) : base(message) { StatusCode = status; }
    }

    /// <summary>
    /// Editor-only ElevenLabs REST client (UnityWebRequest + Task). Retries 429/5xx/network errors with exponential backoff.
    /// Docs read: https://elevenlabs.io/docs/api-reference/text-to-sound-effects/convert  (POST /v1/sound-generation)
    ///            https://elevenlabs.io/docs/api-reference/text-to-speech/convert  (POST /v1/text-to-speech/{voice_id})
    ///            https://elevenlabs.io/docs/api-reference/music/compose  (POST /v1/music)
    ///            https://elevenlabs.io/docs/api-reference/user/subscription/get  (GET /v1/user/subscription)
    /// The API key is only placed in the xi-api-key header and never logged.
    /// </summary>
    public static class ElevenLabsClient
    {
        public const string BaseUrl = "https://api.elevenlabs.io";
        public const string DefaultOutputFormat = "mp3_44100_128";
        public const string DefaultTtsModel = "eleven_multilingual_v2";
        public const int MaxRetries = 4;
        public const int TimeoutSeconds = 180;
        public const float BaseBackoffSeconds = 2f;

        // Documented ranges.
        public const float SfxMinSeconds = 0.5f, SfxMaxSeconds = 30f;
        public const int MusicMinMs = 3000, MusicMaxMs = 600000;

        public static Task<byte[]> SoundEffect(string prompt, float durationSeconds, float promptInfluence, bool loop,
            string outputFormat = DefaultOutputFormat, CancellationToken ct = default)
        {
            var sb = new StringBuilder();
            sb.Append("{\"text\":").Append(Q(prompt));
            if (durationSeconds > 0f) sb.Append(",\"duration_seconds\":").Append(F(Mathf.Clamp(durationSeconds, SfxMinSeconds, SfxMaxSeconds)));
            sb.Append(",\"prompt_influence\":").Append(F(Mathf.Clamp01(promptInfluence)));
            sb.Append(",\"loop\":").Append(loop ? "true" : "false").Append('}');
            return PostAudio("/v1/sound-generation?output_format=" + outputFormat, sb.ToString(), ct);
        }

        public static Task<byte[]> TextToSpeech(string voiceId, string text, string modelId, VoiceSettingsDto settings,
            string outputFormat = DefaultOutputFormat, CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(voiceId)) throw new ArgumentException("voiceId is empty (set ELEVENLABS_VOICE_ID or entry.voiceId)");
            var sb = new StringBuilder();
            sb.Append("{\"text\":").Append(Q(text)).Append(",\"model_id\":").Append(Q(string.IsNullOrEmpty(modelId) ? DefaultTtsModel : modelId));
            sb.Append(",\"voice_settings\":{\"stability\":").Append(F(settings.Stability))
              .Append(",\"similarity_boost\":").Append(F(settings.SimilarityBoost))
              .Append(",\"style\":").Append(F(settings.Style))
              .Append(",\"speed\":").Append(F(settings.Speed)).Append(",\"use_speaker_boost\":true}}");
            return PostAudio("/v1/text-to-speech/" + UnityWebRequest.EscapeURL(voiceId) + "?output_format=" + outputFormat, sb.ToString(), ct);
        }

        /// <summary>Music compose. May be rejected on free plans (402/403); callers should treat that as skippable.</summary>
        public static Task<byte[]> Music(string prompt, float seconds, bool forceInstrumental, string modelId = "music_v1",
            string outputFormat = DefaultOutputFormat, CancellationToken ct = default)
        {
            int ms = Mathf.Clamp(Mathf.RoundToInt(seconds * 1000f), MusicMinMs, MusicMaxMs);
            string body = "{\"prompt\":" + Q(prompt) + ",\"music_length_ms\":" + ms.ToString(CultureInfo.InvariantCulture)
                          + ",\"model_id\":" + Q(modelId) + ",\"force_instrumental\":" + (forceInstrumental ? "true" : "false") + "}";
            return PostAudio("/v1/music?output_format=" + outputFormat, body, ct);
        }

        public static async Task<SubscriptionInfo> GetSubscription(CancellationToken ct = default)
        {
            byte[] data = await Send("GET", "/v1/user/subscription", null, ct);
            return JsonUtility.FromJson<SubscriptionInfo>(Encoding.UTF8.GetString(data));
        }

        private static Task<byte[]> PostAudio(string pathAndQuery, string json, CancellationToken ct) => Send("POST", pathAndQuery, json, ct);

        private static async Task<byte[]> Send(string method, string pathAndQuery, string json, CancellationToken ct)
        {
            string key = ElevenLabsKey.ApiKey;
            if (string.IsNullOrEmpty(key)) throw new ElevenLabsException(0, "ElevenLabs API key not found (.env / env var / UserSettings/elevenlabs.key).");

            for (int attempt = 0; ; attempt++)
            {
                ct.ThrowIfCancellationRequested();
                long status; byte[] data; string error;
                using (var req = new UnityWebRequest(BaseUrl + pathAndQuery, method))
                {
                    req.downloadHandler = new DownloadHandlerBuffer();
                    if (json != null)
                    {
                        req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                        req.SetRequestHeader("Content-Type", "application/json");
                    }
                    req.SetRequestHeader("xi-api-key", key);
                    req.timeout = TimeoutSeconds;
                    await SendAsync(req, ct);
                    status = req.responseCode;
                    data = req.downloadHandler.data;
                    error = req.result == UnityWebRequest.Result.Success ? null : req.error;
                    if (error != null && data != null && data.Length > 0 && data.Length < 2000) error += " | " + Encoding.UTF8.GetString(data);
                }

                if (error == null && status >= 200 && status < 300) return data;

                bool transient = status == 429 || status >= 500 || status == 0;
                if (!transient || attempt >= MaxRetries)
                    throw new ElevenLabsException(status, "ElevenLabs request failed (HTTP " + status + "): " + (error ?? "unknown"));

                float wait = BaseBackoffSeconds * Mathf.Pow(2f, attempt);
                await Task.Delay(TimeSpan.FromSeconds(wait), ct);
            }
        }

        private static Task SendAsync(UnityWebRequest req, CancellationToken ct)
        {
            var tcs = new TaskCompletionSource<bool>();
            var op = req.SendWebRequest();
            op.completed += _ => tcs.TrySetResult(true);
            if (ct.CanBeCanceled) ct.Register(() => { try { req.Abort(); } catch { } tcs.TrySetCanceled(); });
            return tcs.Task;
        }

        private static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        /// <summary>JSON string literal with escaping.</summary>
        public static string Q(string s)
        {
            if (s == null) return "\"\"";
            var sb = new StringBuilder(s.Length + 2).Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4")); else sb.Append(c);
                        break;
                }
            }
            return sb.Append('"').ToString();
        }
    }
}
