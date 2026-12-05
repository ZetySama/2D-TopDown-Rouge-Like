using System.Collections.Generic;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Rough credit estimate. ElevenLabs pages read do not state per-endpoint credit prices, so these constants are
    /// ESTIMATES (tahmini) and should be adjusted against the real dashboard. TTS ~ 1 credit per character.
    /// </summary>
    public static class AudioCostEstimator
    {
        public const float SfxCreditsPerSecond = 20f;     // estimate
        public const float SfxMinCredits = 40f;           // estimate
        public const float CreditsPerTtsCharacter = 1f;   // estimate (multilingual v2)
        public const float MusicCreditsPerSecond = 20f;   // estimate (music pricing not documented on the pages read)

        public struct Estimate
        {
            public int Jobs;
            public float AudioSeconds;
            public int TtsCharacters;
            public float Credits;
            public override string ToString() =>
                Jobs + " jobs, ~" + AudioSeconds.ToString("0") + " s audio, " + TtsCharacters + " TTS chars, tahmini ~" + Credits.ToString("0") + " credits";
        }

        public static float CreditsFor(AudioManifestEntry e)
        {
            switch (e.category)
            {
                case AudioManifestRules.Voice: return (e.text?.Length ?? 0) * CreditsPerTtsCharacter;
                case AudioManifestRules.Music: return e.duration * MusicCreditsPerSecond;
                default: return System.Math.Max(SfxMinCredits, System.Math.Max(0.5f, e.duration) * SfxCreditsPerSecond);
            }
        }

        public static Estimate Sum(IEnumerable<AudioManifestEntry> jobEntries)
        {
            var est = new Estimate();
            foreach (var e in jobEntries)
            {
                est.Jobs++;
                est.Credits += CreditsFor(e);
                if (e.category == AudioManifestRules.Voice) est.TtsCharacters += e.text?.Length ?? 0;
                else est.AudioSeconds += e.duration;
            }
            return est;
        }
    }
}
